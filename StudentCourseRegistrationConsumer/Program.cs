using Core.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MySqlConnector;
using StudentApi;
using StudentApi.Repositories;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddCap(x =>
{
    // CAP storage: PostgreSQL (consumer also needs it)
    x.UsePostgreSql(builder.Configuration.GetConnectionString("Postgres")!);

    // Broker: Kafka
    x.UseKafka(k =>
    {
        k.Servers = "192.168.56.1:9092";
    });

    x.DefaultGroupName = "cap-console-consumer-2";
    x.FailedRetryCount = 5;
    x.FailedRetryInterval = 10; // seconds
});

// Register mysql connection and common repository
var mySqlConnectionString = builder.Configuration.GetConnectionString("MySql");
builder.Services.AddScoped(_ => new MySqlConnection(mySqlConnectionString));
builder.Services.AddScoped<IStudentCourseRepository, StudentCourseRepository>();

// Register the subscriber (will use the Common repository)
builder.Services.AddSingleton<CourseRegistrationSubscriber>();

builder.AddServiceDefaults();

var app = builder.Build();

await app.RunAsync();