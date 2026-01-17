# OpenTelemetry Distributed Tracing Demo Project

![.NET 8](https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet)
![OpenTelemetry](https://img.shields.io/badge/OpenTelemetry-1.14.0-000000?logo=opentelemetry)
![License](https://img.shields.io/badge/License-MIT-green)
![GitHub](https://img.shields.io/github/last-commit/henry-tpwong/OpentelemetryTracingDemo)

> A professional-grade OpenTelemetry distributed tracing demonstration project showcasing end-to-end tracing capabilities across multiple databases and services.

## 📋 Project Overview

This is an OpenTelemetry-based distributed tracing demonstration project, designed specifically to showcase observability best practices in modern microservices architecture. The project includes three main services that demonstrate complete distributed tracing scenarios using multiple databases and technology stacks.

### 🎯 Core Objectives
- **Demonstrate OpenTelemetry tracing capabilities in multi-database environments**
- **Showcase end-to-end distributed request tracing**
- **Provide professional code examples and architecture design**
- **Demonstrate observability best practices and configuration patterns**

## 🏗️ System Architecture

### Component Description

| Component | Technology Stack | Primary Responsibility | Port |
|-----------|------------------|------------------------|------|
| **StudentApi** | .NET 8, ASP.NET Core | Processes student course enrollment requests, coordinates cross-service calls | HTTP: 7002, HTTPS: 8002 |
| **CourseApi** | .NET 8, ASP.NET Core | Provides course information query services | HTTP: 7001, HTTPS: 8001 |
| **StudentCourseRegistrationConsumer** | .NET 8, CAP Framework | Asynchronously processes Kafka messages, maintains course enrollment relationships | N/A |

## 🔧 OpenTelemetry Configuration Details

### Core Tracing Configuration

This project uses the `OpentelemetryTracingDemo.Common` shared library to uniformly configure OpenTelemetry, with the following main features:

```csharp
// Core tracing pipeline configuration
public static TracerProviderBuilder ConfigureOpenTelemetryTracing(TracerProviderBuilder tracing)
{
    return tracing
        .ConfigureTracingSourcesAndSamplers()    // Configure trace sources and samplers
        .ConfigureAspNetCoreInstrumentation()    // ASP.NET Core instrumentation
        .ConfigureHttpClientInstrumentation()    // HTTP client instrumentation
        .ConfigureSqlClientInstrumentation()     // SQL Server instrumentation
        .ConfigureRedisInstrumentation()         // Redis instrumentation
        .ConfigureMySqlInstrumentation()         // MySQL instrumentation
        .ConfigureNpgsqlInstrumentation()        // PostgreSQL instrumentation
        .ConfigureKafkaInstrumentation()         // Kafka instrumentation
        .ConfigureProcessor()                    // Custom processors
        .ConfigureExporters();                   // Exporter configuration
}
```

### Sampling Strategy

```csharp
// Configure high sampling rate for demonstration environment
.SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(0.99)))
```

- **Sampling Rate**: 99% of root traces
- **Strategy**: Parent-based sampling + TraceId ratio sampling
- **Advantage**: High visibility, suitable for demonstration environments

### Custom Processors and Enrichers

#### 1. HeaderAspNetCoreTraceEnricher - Enrich HTTP Request Traces
```csharp
public sealed class HeaderAspNetCoreTraceEnricher : AspNetCoreTraceEnricher
{
    public override void EnrichWithHttpRequest(in TraceEnrichmentBag bag, HttpRequest request)
    {
        var tenantId = request.Headers["X-Tenant-ID"].FirstOrDefault();
        if (!string.IsNullOrEmpty(tenantId))
        {
            bag.Add("header.tenant.id", tenantId);
        }
        // Add client IP and other header information
        bag.Add("http.request.client_ip", request.HttpContext.Connection.RemoteIpAddress?.ToString());
    }
}
```

#### 2. FilterOutSpanProcessor - Filter Unnecessary Trace Spans
```csharp
// Configure in ServiceCollectionExtension.cs
.AddProcessor(new FilterOutSpanProcessor())
```

#### 3. PrefixDbTypeByScopeNameProcessor - Add Database Type Tags Based on Scope Name
```csharp
.AddProcessor(new PrefixDbTypeByScopeNameProcessor())
```

### Database Instrumentation Configuration

#### SQL Server Instrumentation
```csharp
private static TracerProviderBuilder ConfigureSqlClientInstrumentation(this TracerProviderBuilder tracing)
{
    return tracing.AddSqlClientInstrumentation(options =>
    {
        options.RecordException = true;
        options.EnrichWithSqlCommand = (activity, rawCommand) =>
        {
            if (rawCommand is not SqlCommand cmd) return;
            
            activity.SetTag("db.statement", cmd.CommandText);
            activity.SetTag("db.command_type", cmd.CommandType.ToString());
            
            // Add parameter information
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
```

#### Redis Instrumentation
```csharp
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
                 activity.SetTag("is_fast", is_fast);  // Mark fast operations
             };
         }
    );
}
```

### Trace Tag Richness

Each trace span contains the following types of tags:

| Tag Category | Example Tags | Description |
|--------------|--------------|-------------|
| **HTTP Related** | `http.method`, `http.route`, `http.status_code`, `url.path` | HTTP request information |
| **Database Related** | `db.system`, `db.statement`, `db.param.*`, `server.address` | Database operation information |
| **Business Related** | `student.id`, `course.id`, `grade`, `correlation.id` | Business context information |
| **Performance Related** | `is_fast`, `responseLength`, `elapsed_time` | Performance metrics |
| **Error Related** | `exception.message`, `exception.stacktrace`, `error.type` | Error information |
| **Custom Headers** | `header.tenant.id`, `header.x-Emp`, `http.request.client_ip` | Custom HTTP header information |

### CAP (Kafka) Tracing Integration

The project uses the CAP framework for distributed message processing, and OpenTelemetry automatically traces Kafka message publishing and consumption:

```csharp
private static TracerProviderBuilder ConfigureKafkaInstrumentation(this TracerProviderBuilder tracing)
{
    return tracing.AddCapInstrumentation();
}
```

## 🔄 Business Process Tracing

### Process Flow Sequence Diagram

```mermaid
sequenceDiagram
    participant Client
    participant StudentApi
    participant PostgreSQL
    participant CourseApi
    participant SQLServer
    participant MySQL
    participant Redis
    participant Kafka
    participant KafkaConsumer

    Note over Client,KafkaConsumer: Synchronous Validation Phase
    Client->>StudentApi: PUT /api/student/enroll
    StudentApi->>PostgreSQL: Query student info
    PostgreSQL-->>StudentApi: Return student data
    StudentApi->>CourseApi: HTTP call to validate course
	CourseApi->>Redis: Query course info
    Redis-->>CourseApi: Return course data
    CourseApi->>SQLServer: Query course info
    SQLServer-->>CourseApi: Return course data
    CourseApi-->>StudentApi: Return validation result
    StudentApi->>MySQL: Check enrollment existence
    MySQL-->>StudentApi: Return enrollment status
    StudentApi->>Redis: Rate limiting check
    Redis-->>StudentApi: Return check result
    
    Note over Client,KafkaConsumer: Asynchronous Processing Phase
    StudentApi->>Kafka: Publish enrollment event
    StudentApi-->>Client: Return 202 Accepted
    Kafka->>KafkaConsumer: Consume message
    KafkaConsumer->>MySQL: Check duplicate enrollment
    MySQL-->>KafkaConsumer: Return existence status
    alt Already enrolled
        KafkaConsumer->>KafkaConsumer: Log warning, skip
    else Not enrolled
        KafkaConsumer->>MySQL: Insert enrollment record
        MySQL-->>KafkaConsumer: Return inserted ID
    end
```

### Complete Student Course Enrollment Trace Chain

```
PUT /api/student/enroll (Trace Start)
├── Span: StudentApi - Validate Request
│   ├── Span: PostgreSQL - Query Student
│   ├── Span: HTTP Client - Call CourseApi
│   │   └── Span: CourseApi - Process Request
│   │       └── Span: SQL Server - Query Course
│   ├── Span: MySQL - Check Enrollment Relationship
│   ├── Span: Redis - Rate Limiting Check
│   └── Span: Kafka - Publish Message
└── Span: Consumer - Process Message
    └── Span: MySQL - Insert Enrollment Record
```


## 🚀 Quick Start

### Environment Requirements
- **Runtime**: .NET 8.0 SDK
- **Databases**: PostgreSQL 15+, MySQL 8.0+, SQL Server 2022+
- **Cache**: Redis 7.0+
- **Message Queue**: Kafka 3.0+
- **Optional**: OpenTelemetry Collector (for centralized trace data collection)

### One-Click Start/Stop

This project provides batch scripts to simplify service management:

#### Start All Services
```bash
start.bat
```

#### Stop All Services
```bash
stop.bat
```

### Script Description

#### start.bat - One-Click Start
- Start StudentCourseRegistrationConsumer (Kafka consumer)
- Start CourseApi (Port: 7001/8001)
- Start StudentApi (Port: 7002/8002)

#### stop.bat - One-Click Stop
- Stop all microservice processes
- Identify and terminate processes based on window titles

### Test Endpoints
- **StudentApi**: `https://localhost:8002/swagger`
- **CourseApi**: `https://localhost:8001/swagger`

### Test Enrollment Process
```bash
# Test enrollment API using curl
curl -X PUT "https://localhost:8002/api/student/enroll" \
  -H "Content-Type: application/json" \
  -d '{"studentId": 1, "courseId": 101, "grade": 85.5}'
```

## 📁 Project Structure

```
OpentelemetryTracingDemo/
├── CourseApi/                          # Course API Service
│   ├── Controllers/                    # API Controllers
│   ├── Models/                         # Data Models
│   ├── Repositories/                   # Data Access Layer
│   ├── Services/                       # Business Logic Layer
│   ├── Program.cs                      # Application Entry Point
│   └── CourseApi.csproj                # Project File
├── StudentApi/                         # Student API Service
│   ├── Controllers/                    # API Controllers
│   ├── Models/                         # Data Models
│   ├── Repositories/                   # Data Access Layer
│   ├── Services/                       # Business Logic Layer
│   ├── Program.cs                      # Application Entry Point
│   └── StudentApi.csproj               # Project File
├── StudentCourseRegistrationConsumer/  # Kafka Consumer Service
│   ├── CourseRegistrationSubscriber.cs # Message Subscriber
│   ├── Program.cs                      # Application Entry Point
│   └── StudentCourseRegistrationConsumer.csproj
├── OpentelemetryTracingDemo.Common/    # Shared Library
│   ├── ServiceCollectionExtension.cs   # OpenTelemetry Configuration
│   ├── Infrastructures/                # Custom Processors and Enrichers
│   └── OpentelemetryTracingDemo.Common.csproj
├── dbScript/                           # Database Scripts
│   ├── mysql_course_mapping_ddl.sql    # MySQL DDL
│   ├── postgresql_students_ddl.sql     # PostgreSQL DDL
│   └── sqlserver_courses_ddl.sql       # SQL Server DDL
├── Bruno/                              # API Test Collections
│   ├── CourseApi/                      # Course API Tests
│   └── StudentApi/                     # Student API Tests
├── start.bat                           # One-click start script
├── stop.bat                            # One-click stop script
├── README.md                           # Project Documentation
└── OpentelemetryTracingDemo.sln        # Solution File
```


## 📈 Trace Visualization

### Jaeger Trace Example

After successfully running the application, you can view the complete trace chain in Jaeger UI:

![Trace Visualization](https://img.shields.io/badge/Trace-Visualization-blue)

### Trace Screenshot Examples

![Jaeger Interface Overview](assets/jaeger-over-view.png)
*Overall view of the Jaeger tracing interface*

![HTTP Request Tracing](assets/https-tracing.png)
*Distributed tracing of HTTP requests*

![Kafka Message Tracing](assets/kafka-tracing.png)
*Tracing of Kafka message production and consumption*

![MySQL Tracing](assets/mysql-tracing.png)
*Tracing of MySQL database operations*

![PostgreSQL Tracing](assets/postgresql-tracing.png)
*Tracing of PostgreSQL database operations*

![Redis Tracing](assets/redis-tracing.png)
*Tracing of Redis cache operations*

![Bruno API Test Request](assets/bruno-api-request.png)
*Example API test request using Bruno*

### Trace Tag Richness

This project's OpenTelemetry configuration implements rich trace tags, including:
- **Business Context**: Student ID, Course ID, Grade, Correlation ID
- **Technical Metrics**: Response time, database query time, cache hit rate
- **Error Information**: Exception stack trace, error type, HTTP status code
- **Performance Metrics**: Redis operation speed, response length, execution time

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🙏 Acknowledgments

- [OpenTelemetry .NET](https://github.com/open-telemetry/opentelemetry-dotnet) - Powerful observability framework
- [CAP](https://github.com/dotnetcore/CAP) - Distributed transaction solution
- All contributors and users

## 📞 Contact

For questions or suggestions, please contact via:

- GitHub Issues: [Project Issues Page](https://github.com/henry-tpwong/OpentelemetryTracingDemo/issues)

---

**⭐️ If this project is helpful to you, please give it a star!**
