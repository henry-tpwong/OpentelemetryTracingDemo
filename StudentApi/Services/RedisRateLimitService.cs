using StackExchange.Redis;

namespace StudentApi.Services;

public interface IRedisRateLimitService
{
    Task<bool> CheckAndIncrementAsync(int studentId, int limit);
}

public class RedisRateLimitService(IConnectionMultiplexer connectionMultiplexer) : IRedisRateLimitService
{
    private readonly IDatabase _cache = connectionMultiplexer.GetDatabase();

    public async Task<bool> CheckAndIncrementAsync(int studentId, int limit)
    {
        var rateLimitKey = $"ratelimit:student:{studentId}:enroll";

        var current = await _cache.StringIncrementAsync(rateLimitKey);
        if (current == 1)
        {
            // First request in the window, set expiration
            await _cache.KeyExpireAsync(rateLimitKey, TimeSpan.FromMinutes(1));
        }

        return current <= limit;
    }
}