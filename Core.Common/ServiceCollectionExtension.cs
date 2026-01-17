using Core.Common.Infrastructures;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Extensions.Enrichment.AspNetCore;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Core.Common;

public static class ServiceCollectionExtension
{
    public static IHostApplicationBuilder AddServiceDefaults(this IHostApplicationBuilder builder)
    {
        builder.ConfigureOpenTelemetry();

        builder.AddDefaultHealthChecks();

        builder.Services.AddServiceDiscovery();

        builder.Services.ConfigureHttpClientDefaults(http =>
        {
            http.AddStandardResilienceHandler();

            http.AddServiceDiscovery();
        });

        return builder;
    }

    public static IHostApplicationBuilder ConfigureOpenTelemetry(this IHostApplicationBuilder builder)
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        builder.Services.AddSingleton<AspNetCoreTraceEnricher, HeaderAspNetCoreTraceEnricher>();

        builder.Services.AddOpenTelemetry()
            .AddOpenTelemetryHttpModule()
            .AddOpenTelemetryAspNet()
            .ConfigureResource(rb => ConfigureOpenTelemetryResource(rb, builder.Configuration))
            .WithMetrics(ConfigureOpenTelemetryMetrics)
            .WithTracing(ConfigureOpenTelemetryTracing);

        return builder;
    }

    private static void ConfigureOpenTelemetryResource(ResourceBuilder builder, IConfiguration configuration)
    {
        // AddService defines the *identity of this service* and is part of the Resource-level metadata:
        //   - service.name    = the name of this app/service in the whole system (e.g., "MyCourseApi")
        //   - service.version = the deployed version of this service (e.g., "1.0.0")
        // These attributes are attached to *all* telemetry (traces / logs / metrics) emitted by this process,
        // so the observability backend can filter and group data by service.name.
        // Typically, one process/host has exactly one stable service.name.
        var serviceName = configuration.GetValue<string>("ServiceInfo:Name") ?? throw new ArgumentException("Cannot get the service name");
        var serviceVersion = configuration.GetValue<string>("ServiceInfo:Version") ?? throw new ArgumentException("Cannot get the service version");
        builder.AddService(serviceName: serviceName, serviceVersion: serviceVersion, serviceInstanceId: Environment.MachineName);
    }

    private static void ConfigureOpenTelemetryMetrics(MeterProviderBuilder metrics)
    {
        metrics.AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddRuntimeInstrumentation();
    }

    private static void ConfigureOpenTelemetryTracing(TracerProviderBuilder tracing)
    {
        tracing
            .ConfigureTracingSourcesAndSamplers()
            .ConfigureAspNetCoreInstrumentation()
            .ConfigureHttpClientInstrumentation()
            .ConfigureSqlClientInstrumentation()
            .ConfigureRedisInstrumentation()
            .ConfigureMySqlInstrumentation()
            .ConfigureNpgsqlInstrumentation()
            .ConfigureKafkaInstrumentation()
            .ConfigureProcessor()
            .ConfigureExporters();
    }

    private static TracerProviderBuilder ConfigureNpgsqlInstrumentation(this TracerProviderBuilder tracing)
    {
        return tracing.AddNpgsql();
    }

    private static TracerProviderBuilder ConfigureKafkaInstrumentation(this TracerProviderBuilder tracing)
    {
        return tracing.AddCapInstrumentation();
    }

    private static TracerProviderBuilder ConfigureTracingSourcesAndSamplers(this TracerProviderBuilder tracing)
    {
        // AddSource defines *which ActivitySource(s) to additionally listen to*.
        // Important: it is ADDITIVE, not EXCLUSIVE.
        //
        //   - Any ActivitySource that OpenTelemetry instrumentations register internally
        //     (e.g., Microsoft.AspNetCore, OpenTelemetry.Instrumentation.SqlClient,
        //     OpenTelemetry.Instrumentation.StackExchangeRedis, etc.) will still be
        //     listened to when you enable those instrumentations.
        //
        //   - AddSource("OpenTelemetry.Demo.Jaeger") means:
        //       "Also listen to the ActivitySource named 'OpenTelemetry.Demo.Jaeger'"
        //     NOT:
        //       "Only listen to 'OpenTelemetry.Demo.Jaeger' and ignore all others".
        //
        //   - This controls which *custom* ActivitySource(s) from your own code/libraries
        //     are included in tracing, in addition to the ActivitySources that are
        //     automatically enabled by .AddAspNetCoreInstrumentation(),
        //     .AddSqlClientInstrumentation(), .AddRedisInstrumentation(), etc.
        //
        //   - Example:
        //         static ActivitySource Source = new ActivitySource("OpenTelemetry.Demo.Jaeger");
        //     To have spans from this ActivitySource exported, you must configure:
        //         .AddSource("OpenTelemetry.Demo.Jaeger");
        return tracing.AddSource("OpenTelemetry.Demo.Jaeger")
          // IMPORTANT:
          // - Call .SetSampler(...) only once. The last call wins.
          //
          // What this controls:
          // - Sampling decides whether a *root* trace is recorded/exported.
          // - With ParentBasedSampler:
          //   * Root spans (no parent): the inner sampler decides.
          //   * Child spans (has parent): follow the parent's sampling decision.
          //
          // Options:
          //
          // 1) AlwaysOnSampler (dev/test only)
          // - Samples every trace and every span (100%).
          // - Highest visibility, but highest cost.
          // - Example: 1000 requests/sec, ~10 spans/trace => ~10,000 spans/sec exported.
          // .SetSampler(new AlwaysOnSampler())
          //
          // 2) ParentBased + TraceIdRatioBasedSampler (recommended for most cases)
          // - Samples a fixed percentage of *root* traces (probabilistic sampling).
          // - Child spans follow the parent decision.
          // - Much more stable than rate limiting for UI/analytics; avoids "bursty" gaps.
          // - Example: ratio=0.1, 1000 req/sec, ~10 spans/trace
          //   => ~100 traces/sec, ~1000 spans/sec exported.
          // - ratio=0.8 means sample ~80% of root traces.
          .SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(0.99)));
    }

    private static TracerProviderBuilder ConfigureAspNetCoreInstrumentation(this TracerProviderBuilder tracing)
    {
        // OpenTelemetry.Instrumentation.AspNetCore – key points
        //
        // 1) Purpose
        //    - ASP.NET Core auto‑instrumentation library.
        //    - Automatically creates traces (Activities/spans) for incoming ASP.NET Core
        //      HTTP requests and exports them via OpenTelemetry.
        //
        // 2) Default span attributes
        //    For each HTTP request it creates an "http.server" span and adds standard
        //    attributes (see OTel HTTP semantic conventions), e.g.:
        //      - error.type
        //      - http.request.method
        //      - http.request.method_original
        //      - http.response.status_code
        //      - http.route
        //      - network.protocol.version
        //      - user_agent.original
        //      - server.address
        //      - server.port
        //      - url.path
        //      - url.query (values redacted by default → set
        //        OTEL_DOTNET_EXPERIMENTAL_ASPNETCORE_DISABLE_URL_QUERY_REDACTION=true
        //        to disable redaction)
        //      - url.scheme
        //
        // 3) Enrich (custom tags from HttpRequest/HttpResponse/Exception)
        //    - Options:
        //        * EnrichWithHttpRequest(Activity, HttpRequest)
        //        * EnrichWithHttpResponse(Activity, HttpResponse)
        //        * EnrichWithException(Activity, Exception)
        //    - Called only when activity.IsAllDataRequested == true.
        //    - Used to add or override tags,
        //
        //    - Enrich is specific to this instrumentation and gives direct access to
        //      HttpRequest / HttpResponse / Exception; Processors are the more general
        //      extensibility point for any Activity.
        //
        // 4) Callback order (important when overriding defaults)
        //    For each request, callbacks run in this order:
        //      1. Processor OnStart
        //      2. EnrichWithHttpRequest
        //      3. EnrichWithException
        //      4. EnrichWithHttpResponse
        //      5. Processor OnEnd
        //
        // 5) RecordException
        //    - Automatically sets Activity.Status=Error for unhandled exceptions.
        //    - Optional RecordException feature can be enabled to add the exception as
        //      an ActivityEvent on the span, so exception details are visible in the
        //      tracing backend.
        return tracing.AddAspNetCoreInstrumentation(options =>
        {
            options.RecordException = true;
            options.Filter = httpContext =>
            {
                var path = httpContext.Request.Path.Value ?? string.Empty;

                if (path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                if (path.StartsWith("/health", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                if (!path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                return true;
            };
            options.EnrichWithHttpRequest = (activity, httpRequest) =>
            {
                activity.SetTag("requestProtocol", httpRequest.Protocol);
            };
            options.EnrichWithHttpResponse = (activity, httpResponse) =>
            {
                activity.SetTag("responseLength", httpResponse.ContentLength);
                activity.SetTag("responseContentType", httpResponse.ContentType);
            };
            options.EnrichWithException = (activity, exception) =>
            {
                if (exception.Source != null)
                {
                    activity.SetTag("exception.source", exception.Source);
                }
            };
        })
        // ASP.NET Core Telemetry enrichment attaches various types of information to traces generated for incoming HTTP requests.
        //
        // 1. What this package does
        //    - Provides a central place to enrich *ASP.NET Core server spans*
        //      (AddAspNetCoreInstrumentation) for incoming HTTP requests.
        //    - Instead of calling Activity.Current.SetTag(...) everywhere, you implement
        //      an AspNetCoreTraceEnricher and register it once.
        //
        // 2. AspNetCoreTraceEnricher
        //    - Create your own enricher, e.g.:
        //        public sealed class HeaderTraceEnricher : AspNetCoreTraceEnricher { ... }
        //
        //    - Three main hooks, all using TraceEnrichmentBag to add tags:
        //        a) EnrichWithHttpRequest(bag, HttpRequest request)
        //           - Called when the request span is created.
        //           - Add tags from headers, route, query, user claims, tenant ID, etc.
        //
        //        b) EnrichWithHttpResponse(bag, HttpResponse response)
        //           - Called when the response is about to be sent.
        //           - Add tags based on status code or response metadata.
        //
        //        c) EnrichWithException(bag, Exception exception)
        //           - Called when an exception happens during the request.
        //           - Add tags like exception type, message, custom error category.
        //
        // 3. Registration
        //    - Enrichers are registered via DI, e.g.:
        //        services.TryAddAspNetCoreTraceEnricher<HeaderTraceEnricher>();
        //    - After registration, the enricher runs for *every* inbound HTTP trace,
        //      so you get consistent tags (tenant/user/correlation/error info) across the app.
        .TryAddAspNetCoreTraceEnricher<HeaderAspNetCoreTraceEnricher>();
    }

    private static TracerProviderBuilder ConfigureHttpClientInstrumentation(this TracerProviderBuilder tracing)
    {
        return tracing.AddHttpClientInstrumentation(options =>
        {
            options.FilterHttpRequestMessage = request =>
            {
                var url = request.RequestUri?.ToString() ?? string.Empty;

                if (url.Contains("getScriptTag", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                if (url.Contains("/swagger", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                };

                return true;
            };
            options.EnrichWithHttpRequestMessage = (activity, httpRequestMessage) =>
            {
                activity.SetTag("requestContent", httpRequestMessage.Content?.ReadAsStringAsync().Result);
            };
            options.EnrichWithHttpResponseMessage = (activity, httpResponseMessage) =>
            {
                if (!httpResponseMessage.IsSuccessStatusCode)
                {
                    activity.SetTag("responseErrorContent", httpResponseMessage.Content.ReadAsStringAsync().Result);
                }
            };
            // Note: Called for all runtimes.
            options.EnrichWithException = (activity, exception) =>
            {
                activity.SetTag("stackTrace", exception.StackTrace);
            };
        })
        // HTTP Telemetry enrichment attaches various types of information to traces generated for outgoing HTTP requests.
        .TryAddHttpClientTraceEnricher<HeaderHttpClientTraceEnricher>();
    }

    private static TracerProviderBuilder ConfigureSqlClientInstrumentation(this TracerProviderBuilder tracing)
    {
        return tracing.AddSqlClientInstrumentation(options =>
        {
            options.RecordException = true;
            options.EnrichWithSqlCommand = (activity, rawCommand) =>
            {
                if (rawCommand is not SqlCommand cmd)
                {
                    return;
                }

                activity.SetTag("db.statement", cmd.CommandText);
                activity.SetTag("db.command_type", cmd.CommandType.ToString());

                if (cmd.Connection != null)
                {
                    activity.SetTag("db.name", cmd.Connection.Database);
                    activity.SetTag("server.address", cmd.Connection.DataSource);
                }

                if (cmd.Parameters.Count > 0)
                {
                    foreach (SqlParameter p in cmd.Parameters)
                    {
                        activity.SetTag($"db.query.parameter.{p.ParameterName}", p.Value?.ToString());
                    }
                }
            };
        });
    }

    private static TracerProviderBuilder ConfigureRedisInstrumentation(this TracerProviderBuilder tracing)
    {
        return tracing.AddRedisInstrumentation(
             name: "cache-redis",
             serviceKey: "cache",
             configure: options =>
             {
                 options.SetVerboseDatabaseStatements = true;
                 options.Enrich = (activity, command) =>
                 {
                     var is_fast = command.ProfiledCommand.ElapsedTime < TimeSpan.FromMilliseconds(100);
                     activity.SetTag("is_fast", is_fast);
                 };
             }
        );
    }

    private static TracerProviderBuilder ConfigureMySqlInstrumentation(this TracerProviderBuilder tracing)
    {
        // mysql tracing
        return tracing.AddSource("MySqlConnector");
    }

    private static TracerProviderBuilder ConfigureProcessor(this TracerProviderBuilder tracing)
    {
        return tracing
            .AddProcessor(new FilterOutSpanProcessor())
            .AddProcessor(new PrefixDbTypeByScopeNameProcessor());
    }

    private static TracerProviderBuilder ConfigureExporters(this TracerProviderBuilder tracing)
    {
        return tracing.AddConsoleExporter()
            .AddOtlpExporter(options =>
            {
                // OTEL Collector's endpoint
                options.Endpoint = new Uri("http://192.168.56.1:4317");
                options.Protocol = OtlpExportProtocol.Grpc;
                options.BatchExportProcessorOptions.ScheduledDelayMilliseconds = 5000;
                options.BatchExportProcessorOptions.MaxQueueSize = 5000;
                options.BatchExportProcessorOptions.MaxExportBatchSize = 5000;
            });
    }

    public static OpenTelemetryBuilder AddOpenTelemetryHttpModule(this OpenTelemetryBuilder openTelemetryBuilder)
    {
        // library: OpenTelemetry.Instrumentation.AspNet.TelemetryHttpModule

        // https://github.com/open-telemetry/opentelemetry-dotnet-contrib/blob/main/src/OpenTelemetry.Instrumentation.AspNet.TelemetryHttpModule/README.md
        //
        // - This library is for classic ASP.NET on .NET Framework (System.Web, web.config),
        //   not for ASP.NET Core.
        //
        // - It provides a HttpModule ("TelemetryHttpModule") that wires into the IIS/ASP.NET
        //   request pipeline and gives you a skeleton for OpenTelemetry tracing/metrics
        //   for each incoming HTTP request.
        //
        // What problem does it solve?
        // - In traditional ASP.NET (non-Core), the request lifecycle is driven by IIS +
        //   HttpModule/HttpHandler. Without this library you would have to manually:
        //     * Create an Activity (trace span) in BeginRequest,
        //     * Extract trace context from HTTP headers,
        //     * End the Activity in EndRequest and add tags, etc.
        // - TelemetryHttpModule abstracts this boilerplate for you:
        //     * For every incoming HTTP request, it creates a root Activity,
        //     * Extracts trace context from headers (W3C traceparent + baggage),
        //     * Invokes callbacks when the request starts/stops or when an exception occurs,
        //       so you can add your own tags/events/metrics in those callbacks.
        //
        // In short: it's a helper module that lets legacy ASP.NET (Mvc/WebForms/WebAPI on
        // System.Web) participate in distributed tracing/metrics with OpenTelemetry,
        // without you having to manually hook into BeginRequest/EndRequest yourself.
        return openTelemetryBuilder;
    }

    public static OpenTelemetryBuilder AddOpenTelemetryAspNet(this OpenTelemetryBuilder openTelemetryBuilder)
    {
        // OpenTelemetry.Instrumentation.AspNet:
        //
        // https://github.com/open-telemetry/opentelemetry-dotnet-contrib/blob/main/src/OpenTelemetry.Instrumentation.AspNet/README.md
        //
        // - Instrumentation library for classic ASP.NET on .NET Framework
        //   (System.Web: MVC5 / WebForms / Web API), not for ASP.NET Core.
        // - Automatically turns every incoming HTTP request into OpenTelemetry
        //   traces + metrics and exports them to your chosen backend
        //   (OTLP, Jaeger, other APM, etc.).
        //
        // What does it do at a high level?
        // 1) Traces: automatically create an Activity (span) per ASP.NET request
        //    - Creates an "http.server" server span for each incoming request.
        //    - Adds standard tags like: http.method, url.path, http.status_code, etc.
        //    - Extracts trace context from HTTP headers so traces can be correlated
        //      across multiple services.
        //    - Exposes options to customize behavior:
        //        * Filter: decide which requests should be collected.
        //        * EnrichWithHttpRequest / EnrichWithHttpResponse / EnrichWithException:
        //          add custom tags based on the raw HttpRequestBase / HttpResponseBase / Exception.
        //
        // 2) Wires up HttpModule + OpenTelemetry pipeline for you
        //    - Internally depends on TelemetryHttpModule (the lower-level HttpModule).
        //    - You add TelemetryHttpModule in web.config (<system.webServer><modules>...).
        //    - In Global.asax, you create TracerProvider / MeterProvider with
        //      .AddAspNetInstrumentation(), and Dispose() them on Application_End.
        //    - Result: legacy ASP.NET apps get automatic tracing + metrics with minimal glue code.
        return openTelemetryBuilder;
    }

    public static IHostApplicationBuilder AddDefaultHealthChecks(this IHostApplicationBuilder builder)
    {
        builder.Services.AddHealthChecks()
            // Add a default liveness check to ensure app is responsive
            .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

        return builder;
    }

    public static WebApplication MapDefaultEndpoints(this WebApplication app)
    {
        // Adding health checks endpoints to applications in non-development environments has security implications.
        // See https://aka.ms/dotnet/aspire/healthchecks for details before enabling these endpoints in non-development environments.
        if (app.Environment.IsDevelopment())
        {
            // All health checks must pass for app to be considered ready to accept traffic after starting
            app.MapHealthChecks("/health");

            // Only health checks tagged with the "live" tag must pass for app to be considered alive
            app.MapHealthChecks("/alive", new HealthCheckOptions
            {
                Predicate = r => r.Tags.Contains("live")
            });
        }

        return app;
    }
}
