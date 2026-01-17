using CourseApi.Models;
using DotNetCore.CAP;
using StudentApi.Models;

namespace StudentApi.Services;

public interface ICourseService
{
    Task<IEnumerable<Course>> GetCoursesById(int[] courseIds);
    Task RegistrationEvent(CourseRegistrationEvent courseRegistrationEvent);
}

public class CourseService(IHttpClientFactory httpClientFactory, ICapPublisher capPublisher) : ICourseService
{
    public async Task<IEnumerable<Course>> GetCoursesById(int[] courseIds)
    {
        var httpClient = httpClientFactory.CreateClient("CourseApi");
        var query = string.Join("&", courseIds.Select(id => $"ids={id}"));
        var url = $"api/course?{query}";

        var apiResponse = await httpClient.GetFromJsonAsync<ApiResponse<IEnumerable<Course>>>(url);

        if (apiResponse is null)
        {
            return Enumerable.Empty<Course>();
        }

        if (!apiResponse.Success)
        {
            return Enumerable.Empty<Course>();
        }

        return apiResponse.Data ?? Enumerable.Empty<Course>();
    }

    public async Task RegistrationEvent(CourseRegistrationEvent courseRegistrationEvent)
    {
        await capPublisher.PublishAsync("student-enroll", courseRegistrationEvent);
    }
}
