using StudentApi.Models;
using StudentApi.Repositories;

namespace StudentApi.Services;

public interface IStudentCourseService
{
    Task<IEnumerable<StudentCourseMapping>> GetCourseByStudentIdAsync(int studentId);
    Task<bool> CheckEnrollmentExistsAsync(int studentId, int courseId);
    Task<int> EnrollStudentAsync(StudentCourseMapping mapping);
}

public class StudentCourseService(IStudentCourseRepository studentCourseRepository) : IStudentCourseService
{
    public async Task<IEnumerable<StudentCourseMapping>> GetCourseByStudentIdAsync(int studentId)
    {
        return await studentCourseRepository.GetCourseByStudentIdAsync(studentId);
    }

    public async Task<bool> CheckEnrollmentExistsAsync(int studentId, int courseId)
    {
        return await studentCourseRepository.ExistsAsync(studentId, courseId);
    }

    public async Task<int> EnrollStudentAsync(StudentCourseMapping mapping)
    {
        return await studentCourseRepository.InsertAsync(mapping);
    }
}
