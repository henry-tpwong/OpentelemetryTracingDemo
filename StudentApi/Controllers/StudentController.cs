using Microsoft.AspNetCore.Mvc;
using StudentApi.Models;
using StudentApi.Services;

namespace StudentApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class StudentController : ControllerBase
{
    private int GetCurrentPort() => HttpContext.Request.Host.Port ?? 0;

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

    [HttpPut("enroll")]
    public async Task<ActionResult<ApiResponse<object>>> EnrollStudent(
        [FromBody] EnrollRequest request,
        [FromServices] IStudentService studentService,
        [FromServices] ICourseService courseService,
        [FromServices] IStudentCourseService studentCourseService,
        [FromServices] IRedisRateLimitService rateLimitService,
        [FromServices] ILogger<StudentController> logger)
    {
        var correlationId = Guid.NewGuid().ToString();

        try
        {
            // Validate request model
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                throw new ArgumentException($"Invalid request: {string.Join(", ", errors)}");
            }

            // Verify student exists (PostgreSQL)
            var student = await studentService.GetStudentByIdAsync(request.StudentId);
            if (student == null)
            {
                return NotFound(ApiResponse<object>.ErrorResponse($"Student with ID {request.StudentId} not found", port: GetCurrentPort()));
            }

            // Verify course exists (HTTPS call to CourseApi)
            var course = await courseService.GetCoursesById([request.CourseId]);
            if (course == null)
            {
                return NotFound(ApiResponse<object>.ErrorResponse($"Course with ID {request.CourseId} not found", port: GetCurrentPort()));
            }

            // Check if already enrolled (MySQL)
            var existingMappings = await studentCourseService.GetCourseByStudentIdAsync(request.StudentId);
            if (existingMappings.Any(m => m.CourseId == request.CourseId))
            {
                return BadRequest(ApiResponse<object>.ErrorResponse($"Student {request.StudentId} is already enrolled in course {request.CourseId}", port: GetCurrentPort()));
            }

            // Redis rate limiting check
            var isAllowed = await rateLimitService.CheckAndIncrementAsync(request.StudentId, limit: 5);
            if (!isAllowed)
            {
                return StatusCode(429, ApiResponse<object>.ErrorResponse($"Rate limit exceeded for student {request.StudentId}. Please try again later.", port: GetCurrentPort()));
            }

            // Create course registration event (includes Grade)
            var registrationEvent = new CourseRegistrationEvent
            {
                StudentId = request.StudentId,
                CourseId = request.CourseId,
                Grade = request.Grade,
                RegistrationTime = DateTime.UtcNow,
                RegistrationSource = "StudentApi",
                CorrelationId = correlationId,
            };

            // Send Kafka event
            await courseService.RegistrationEvent(registrationEvent);

            logger.LogInformation("Course registration event sent for student {StudentId}, course {CourseId}, grade {Grade}, correlation {CorrelationId}",
                request.StudentId, request.CourseId, request.Grade, correlationId);

            // Return 202 Accepted
            var responseData = new
            {
                StudentId = request.StudentId,
                CourseId = request.CourseId,
                Grade = request.Grade,
                CorrelationId = correlationId,
                Message = "Course registration request accepted and is being processed asynchronously",
                Timestamp = DateTime.UtcNow
            };

            return Accepted(ApiResponse<object>.SuccessResponse("Course registration request accepted", responseData, port: GetCurrentPort()));
        }
        catch (ArgumentException ex)
        {
            logger.LogError(ex, "Validation error for student {StudentId}, course {CourseId}",
                request.StudentId, request.CourseId);

            return BadRequest(ApiResponse<object>.ErrorResponse(
                ex.Message,
                port: GetCurrentPort()));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing course registration for student {StudentId}, course {CourseId}",
                request.StudentId, request.CourseId);

            return StatusCode(500, ApiResponse<object>.ErrorResponse(
                $"An error occurred while processing your request. Correlation ID: {correlationId}",
                port: GetCurrentPort()));
        }
    }
}
