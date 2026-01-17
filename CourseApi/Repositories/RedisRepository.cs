using CourseApi.Models;
using StackExchange.Redis;
using System.Text.Json;

namespace CourseApi.Repositories;

public interface IRedisRepository
{
    Task<Course?> GetByIdAsync(int id);
    Task SetByIdAsync(Course? course);
}
public sealed class RedisRepository(IDatabase cache) : IRedisRepository
{
    private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(5);
    private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static string GetCourseKey(int id) => $"course:{id}";
    public async Task<Course?> GetByIdAsync(int id)
    {
        var cacheKey = GetCourseKey(id);
        var cachedData = await cache.StringGetAsync(cacheKey);

        if (string.IsNullOrEmpty(cachedData))
        {
            return null;
        }
        return JsonSerializer.Deserialize<Course>(cachedData, _jsonOptions);
    }

    public async Task SetByIdAsync(Course? course)
    {
        if (course is null)
        {
            return;
        }
        var cacheKey = GetCourseKey(course.Id);
        var serializedCourse = JsonSerializer.Serialize(course, _jsonOptions);
        await cache.StringSetAsync(cacheKey, serializedCourse, _cacheExpiration);
    }
}
