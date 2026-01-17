using Microsoft.AspNetCore.Http;
using OpenTelemetry.Extensions.Enrichment;
using OpenTelemetry.Extensions.Enrichment.AspNetCore;

namespace Core.Common.Infrastructures;

/**
 * ASP.NET Core Telemetry enrichment attaches various types of information to traces generated for INCOMING HTTP REQUESTS.
 */
public sealed class HeaderAspNetCoreTraceEnricher : AspNetCoreTraceEnricher
{
    public override void EnrichWithHttpRequest(in TraceEnrichmentBag bag, HttpRequest request)
    {
        var tenantId = request.Headers["X-Tenant-ID"].FirstOrDefault();
        if (!string.IsNullOrEmpty(tenantId))
        {
            bag.Add("header.tenant.id", tenantId);
        }

        var location = request.Headers["X-Location"].FirstOrDefault();
        if (!string.IsNullOrEmpty(location))
        {
            bag.Add("header.id", location);
        }

        var emp = request.Headers["X-Emp"].FirstOrDefault();
        if (!string.IsNullOrEmpty(emp))
        {
            bag.Add("header.x-Emp", emp);
        }

        bag.Add("http.request.client_ip", request.HttpContext.Connection.RemoteIpAddress?.ToString());
    }

    public override void EnrichWithException(in TraceEnrichmentBag bag, Exception exception)
    {
        bag.Add("exception.type", exception.GetType().Name);
    }
}