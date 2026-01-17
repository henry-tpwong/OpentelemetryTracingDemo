using Dapper;
using MySqlConnector;
using StudentCourseRegistrationConsumer.Models;

namespace StudentApi.Repositories;

public interface IStudentCourseRepository
{
    Task<IEnumerable<StudentCourseMapping>> GetCourseByStudentIdAsync(int studentId);
    Task<bool> ExistsAsync(int studentId, int courseId);
    Task<int> InsertAsync(StudentCourseMapping mapping);
}

public class StudentCourseRepository(MySqlConnection connection) : IStudentCourseRepository
{
    public async Task<IEnumerable<StudentCourseMapping>> GetCourseByStudentIdAsync(int studentId)
    {
        var sql = @"
            SELECT id as Id, student_id as StudentId, course_id as CourseId, 
                    enrollment_date as EnrollmentDate, grade as Grade, status as Status, 
                    created_at as CreatedAt, updated_at as UpdatedAt
            FROM student_course_mappings
            WHERE student_id = @studentId";

        return await connection.QueryAsync<StudentCourseMapping>(sql, new { studentId });
    }

    public async Task<bool> ExistsAsync(int studentId, int courseId)
    {
        var sql = "SELECT COUNT(*) FROM student_course_mappings WHERE student_id = @studentId AND course_id = @courseId";
        var count = await connection.ExecuteScalarAsync<int>(sql, new { studentId, courseId });
        return count > 0;
    }

    public async Task<int> InsertAsync(StudentCourseMapping mapping)
    {
        var sql = @"
            INSERT INTO student_course_mappings 
            (student_id, course_id, enrollment_date, grade, status, created_at, updated_at) 
            VALUES 
            (@StudentId, @CourseId, @EnrollmentDate, @Grade, @Status, @CreatedAt, @UpdatedAt);
            SELECT LAST_INSERT_ID();";

        // Ensure the status is correct
        if (mapping.Status == 0)
        {
            mapping.Status = EnrollmentStatus.ENROLLED;
        }

        var param = new
        {
            mapping.StudentId,
            mapping.CourseId,
            mapping.EnrollmentDate,
            mapping.Grade,
            Status = mapping.Status.ToString(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var id = await connection.ExecuteScalarAsync<int>(sql, param);
        mapping.Id = id;
        return id;
    }
}
