using OpenTelemetry.Extensions.Enrichment;
using OpenTelemetry.Extensions.Enrichment.Http;

namespace Core.Common.Infrastructures;

/**
 * HTTP Telemetry enrichment attaches various types of information to traces generated for OUTGOING HTTP REQUESTS.
 */
public sealed class HeaderHttpClientTraceEnricher : HttpClientTraceEnricher
{
    public override void EnrichWithRequest(in TraceEnrichmentBag bag, HttpRequestMessage httpRequestMessage)
    {
        if (httpRequestMessage.Headers.TryGetValues("x-Emp", out var x_emps))
        {
            bag.Add("header.x-Emp", x_emps.FirstOrDefault());
        }
        return;
    }
}
