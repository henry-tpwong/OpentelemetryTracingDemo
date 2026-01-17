using OpenTelemetry;
using System.Diagnostics;

namespace Core.Common.Infrastructures;

public sealed class FilterOutSpanProcessor : BaseProcessor<Activity>
{
    public override void OnEnd(Activity activity)
    {
        if (ShouldDrop(activity))
        {
            activity.ActivityTraceFlags &= ~ActivityTraceFlags.Recorded;
        }

        base.OnEnd(activity);
    }

    private static bool ShouldDrop(Activity activity)
    {
        if (activity.Kind != ActivityKind.Client)
        {
            return false;
        };

        var dbSystem = activity.GetTagItem("db.system.name") as string;
        if (!string.Equals(dbSystem, "postgresql", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var name = activity.DisplayName ?? activity.OperationName ?? string.Empty;

        return name.Contains("CONNECT", StringComparison.OrdinalIgnoreCase);
    }
}