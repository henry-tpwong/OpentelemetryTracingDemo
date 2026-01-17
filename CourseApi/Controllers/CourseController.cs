using CourseApi.Models;
using CourseApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace CourseApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class CourseController : ControllerBase
{
    private int GetCurrentPort() => HttpContext.Request.Host.Port ?? 0;

    // GET: api/courses/healthcheck
    [HttpGet("healthcheck")]
    public ActionResult<ApiResponse<object>> HealthCheck([FromServices] IConfiguration configuration)
    {
        var healthInfo = new
        {
            Status = "Healthy",
            Service = configuration.GetValue<string>("ServiceInfo:Name"),
            Timestamp = DateTime.UtcNow,
            Version = configuration.GetValue<string>("ServiceInfo:Version"),
            Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Unknown"
        };

        return ApiResponse<object>.SuccessResponse("Service is healthy and running", healthInfo, port: GetCurrentPort());
    }

    // GET: api/courses?ids=1&ids=2&ids=3
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<Course>>>> GetCoursesByIds(
        [FromQuery] List<int> ids,
        [FromServices] ICourseService courseService)
    {
        if (ids == null || ids.Count == 0)
        {
            return BadRequest(ApiResponse<IEnumerable<Course>>
                .ErrorResponse("At least one id is required", port: GetCurrentPort()));
        }

        var courses = await courseService.GetCourseByIdsAsync(ids);

        if (courses == null || !courses.Any())
        {
            return NotFound(ApiResponse<IEnumerable<Course>>
                .ErrorResponse("No courses found for specified ids", port: GetCurrentPort()));
        }

        return ApiResponse<IEnumerable<Course>>
            .SuccessResponse("Courses retrieved successfully", courses!, port: GetCurrentPort());
    }
}
