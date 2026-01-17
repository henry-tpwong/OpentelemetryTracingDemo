using DotNetCore.CAP;
using Microsoft.Extensions.Logging;
using StudentApi.Models;
using StudentApi.Repositories;
using StudentCourseRegistrationConsumer.Models;

namespace StudentApi;

public class CourseRegistrationSubscriber(ILogger<CourseRegistrationSubscriber> logger, IStudentCourseRepository studentCourseRepository) : ICapSubscribe
{
    [CapSubscribe("student-enroll")]
    public async Task Handle(CourseRegistrationEvent e)
    {
        logger.LogInformation(
            "Processing course registration for student {StudentId}, course {CourseId}, grade {Grade}, correlation {CorrelationId}",
            e.StudentId, e.CourseId, e.Grade, e.CorrelationId);

        try
        {
            // Check if a registration record already exists
            var exists = await studentCourseRepository.ExistsAsync(e.StudentId, e.CourseId);

            if (exists)
            {
                logger.LogWarning(
                    "Student {StudentId} is already enrolled in course {CourseId}. Skipping.",
                    e.StudentId, e.CourseId);
                return;
            }

            // Create a new registration record, including grade field
            var mapping = new StudentCourseMapping
            {
                StudentId = e.StudentId,
                CourseId = e.CourseId,
                EnrollmentDate = e.RegistrationTime,
                Grade = e.Grade,
                Status = EnrollmentStatus.ENROLLED
                // CreatedAt and UpdatedAt will be set by the repository
            };

            var id = await studentCourseRepository.InsertAsync(mapping);

            logger.LogInformation(
                "Successfully enrolled student {StudentId} in course {CourseId} with grade {Grade}. Inserted ID: {Id}",
                e.StudentId, e.CourseId, e.Grade, id);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Failed to process registration for student {StudentId}, course {CourseId}",
                e.StudentId, e.CourseId);
            throw; // Let CAP's retry mechanism handle it
        }
    }
}
