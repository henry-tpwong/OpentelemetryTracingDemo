using CourseApi.Models;
using CourseApi.Repositories;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CourseApi.Services;

public interface ICourseService
{
    Task<IEnumerable<Course?>> GetCourseByIdsAsync(List<int> ids);
}

public class CourseService(IRedisRepository redisRepository, ICourseRepository courseRepository) : ICourseService
{
    public async Task<IEnumerable<Course?>> GetCourseByIdsAsync(List<int> ids)
    {
        var result = new List<Course?>();
        var missingIds = new List<int>();

        // Step 1: Check Redis cache for each ID
        foreach (var id in ids)
        {
            var course = await redisRepository.GetByIdAsync(id);
            if (course is null)
            {
                missingIds.Add(id);
            }
            else
            {
                result.Add(course);
            }
        }

        // Step 2: If there are missing IDs, query them via stored procedure
        if (missingIds.Count > 0)
        {
            var coursesFromSp = await courseRepository.GetCoursesByIdsAsync(missingIds);
            
            // Step 3: Cache the results from stored procedure
            foreach (var course in coursesFromSp)
            {
                if (course is not null)
                {
                    await redisRepository.SetByIdAsync(course);
                    result.Add(course);
                }
            }
        }

        // Step 4: Insert audit logs for all IDs (for tracing demonstration)
        await courseRepository.InsertAuditAsync(ids);

        return result.OrderBy(c => c?.Id);
    }
}
