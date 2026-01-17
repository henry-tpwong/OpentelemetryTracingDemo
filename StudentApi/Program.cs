using Core.Common;
using MySqlConnector;
using Npgsql;
using StackExchange.Redis;
using StudentApi.Repositories;
using StudentApi.Services;
using System.Data.Common;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add HTTP client for calling CourseApi
builder.Services.AddHttpClient("CourseApi", client =>
{
    client.BaseAddress = new Uri("https://localhost:8001");
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});

// Register postgresql
builder.Services.AddNpgsqlDataSource(builder.Configuration.GetConnectionString("Postgres")!, dataSourceBuilder =>
{
    dataSourceBuilder.ConfigureTracing(o => o
         // Set the command SQL as the span name
         .ConfigureCommandSpanNameProvider(cmd =>
         {
             var text = cmd.CommandText?.Trim();
             if (string.IsNullOrEmpty(text))
                 return "db.sql";

             // Non-strict parsing, but can extract SELECT/INSERT/UPDATE/DELETE types
             var first = text.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                             .FirstOrDefault()?.ToUpperInvariant();

             return first is null ? "db.sql" : $"db.{first}";
         })
        // Filter out COMMIT commands
        .ConfigureCommandFilter(cmd =>
        {
            var sql = cmd.CommandText?.TrimStart();
            if (string.IsNullOrEmpty(sql)) return true;

            return !(sql.StartsWith("COMMIT", StringComparison.OrdinalIgnoreCase)
                || sql.StartsWith("BEGIN", StringComparison.OrdinalIgnoreCase)
                || sql.StartsWith("ROLLBACK", StringComparison.OrdinalIgnoreCase)
                || sql.StartsWith("SET ", StringComparison.OrdinalIgnoreCase)
                || sql.StartsWith("SHOW ", StringComparison.OrdinalIgnoreCase));
        })
        .ConfigureCommandEnrichmentCallback((activity, command) =>
        {
            foreach (DbParameter p in command.Parameters)
            {
                activity.SetTag($"db.param.{p.ParameterName}", p.Value);
            }
        }));
    dataSourceBuilder.EnableParameterLogging(true);
});
builder.Services.AddScoped<IStudentRepository, StudentRepository>();

// Register mysql, student and course mapping
var mySqlConnectionString = builder.Configuration.GetConnectionString("MySql");
builder.Services.AddScoped(_ => new MySqlConnection(mySqlConnectionString));
// Register the Common repository
builder.Services.AddScoped<IStudentCourseRepository, StudentCourseRepository>();

// Register Redis for rate limiting
builder.Services.AddKeyedSingleton<IConnectionMultiplexer>("cache", (sp, key) =>
{
    var redisConnectionString = builder.Configuration.GetConnectionString("Redis");
    return ConnectionMultiplexer.Connect(redisConnectionString!);
});
builder.Services.AddScoped<IRedisRateLimitService>(c =>
{
    var connectionMultiplexer = c.GetKeyedService<IConnectionMultiplexer>("cache");
    return new RedisRateLimitService(connectionMultiplexer!);
});


builder.Services.AddScoped<IStudentCourseService, StudentCourseService>();
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<ICourseService, CourseService>();

builder.Services.AddHttpContextAccessor();

builder.Services.AddCap(x =>
{
    // Which DB the event table exists in (Outbox/retries rely on it)
    x.UsePostgreSql(datasource =>
    {
        var npgsqlDataSourceBuilder = new NpgsqlDataSourceBuilder(builder.Configuration.GetConnectionString("Postgres")!);

        datasource.DataSource = npgsqlDataSourceBuilder
                .ConfigureTracing(o => o
                // Filter out COMMIT commands
                .ConfigureCommandFilter(cmd =>
                {
                    var sql = cmd.CommandText?.TrimStart();

                    if (string.IsNullOrEmpty(sql))
                    {
                        return true;
                    };

                    var shouldDrop =
                        sql.StartsWith("COMMIT", StringComparison.OrdinalIgnoreCase) ||
                        sql.StartsWith("BEGIN", StringComparison.OrdinalIgnoreCase) ||
                        sql.StartsWith("ROLLBACK", StringComparison.OrdinalIgnoreCase) ||
                        sql.StartsWith("SET ", StringComparison.OrdinalIgnoreCase) ||
                        sql.StartsWith("SHOW ", StringComparison.OrdinalIgnoreCase) ||
                        // filter cap postgresql
                        sql.Contains("\"cap\".\"published\"", StringComparison.OrdinalIgnoreCase) ||
                        sql.Contains("\"cap\".\"received\"", StringComparison.OrdinalIgnoreCase);

                    if (!shouldDrop)
                        Console.WriteLine($"{cmd.Connection.ProcessID} {sql}");

                    return !shouldDrop;
                })
                .ConfigureCommandSpanNameProvider(cmd =>
                {
                    var text = cmd.CommandText?.Trim();
                    if (string.IsNullOrEmpty(text))
                    {
                        return "db.sql";
                    }

                    // Non-strict parsing, but can extract SELECT/INSERT/UPDATE/DELETE types
                    var first = text.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                                    .FirstOrDefault()?.ToUpperInvariant();

                    return first is null ? "db.sql" : $"db.{first}";
                })
                .ConfigureCommandEnrichmentCallback((activity, command) =>
                {
                    foreach (DbParameter p in command.Parameters)
                    {
                        activity.SetTag($"db.param.{p.ParameterName}", p.Value);
                    }
                }))
                .Build();
    });

    // CAP uses Kafka as message broker
    x.UseKafka(k =>
    {
        k.Servers = "192.168.56.1:9092";
    });

    x.FailedRetryCount = 5;
    x.FailedRetryInterval = 10; // seconds
    x.DefaultGroupName = "cap-student-service";
});

builder.AddServiceDefaults();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();



app.Run();
app.UseHttpsRedirection();
