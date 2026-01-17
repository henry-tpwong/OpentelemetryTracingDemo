using StudentApi.Models;
using StudentApi.Repositories;

namespace StudentApi.Services;

public interface IStudentService
{
    Task<Student?> GetStudentByIdAsync(int id);
}

public class StudentService(IStudentRepository studentRepository, IHttpClientFactory httpClientFactory) : IStudentService
{
    public async Task<Student?> GetStudentByIdAsync(int id)
    {
        return await studentRepository.GetByIdAsync(id);
    }
}
