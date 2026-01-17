using OpenTelemetry;
using System.Diagnostics;

namespace Core.Common.Infrastructures;

public sealed class PrefixDbTypeByScopeNameProcessor : BaseProcessor<Activity>
{
    public override void OnStart(Activity activity)
    {
        // Only modify client spans to avoid affecting server/root operation names
        if (activity.Kind != ActivityKind.Client)
        {
            base.OnStart(activity);
            return;
        }

        var kind = InferKindFromScopeName(activity.Source.Name)
                   ?? InferKindFromDbSystemTag(activity);

        if (!string.IsNullOrWhiteSpace(kind))
        {
            var prefix = $"{kind}: ";
            if (!activity.DisplayName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                activity.DisplayName = prefix + activity.DisplayName;
            }

            activity.SetTag("app.datastore", kind);
        }

        base.OnStart(activity);
    }

    private static string? InferKindFromScopeName(string? scopeName)
    {
        if (string.IsNullOrWhiteSpace(scopeName))
        {
            return null;
        }

        if (scopeName.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) ||
            scopeName.Contains("Npgsql.OpenTelemetry", StringComparison.OrdinalIgnoreCase))
        {
            return "postgresql";
        }

        if (scopeName.Contains("SqlClient", StringComparison.OrdinalIgnoreCase))
        {
            return "mssql";
        }

        if (scopeName.Contains("MySql", StringComparison.OrdinalIgnoreCase))
        {
            return "mysql";
        }

        if (scopeName.Contains("StackExchange.Redis", StringComparison.OrdinalIgnoreCase) ||
            scopeName.Contains("Redis", StringComparison.OrdinalIgnoreCase))
        {
            return "redis";
        }

        return null;
    }

    private static string? InferKindFromDbSystemTag(Activity activity) => activity.GetTagItem("db.system")?.ToString();
}