using Dapper;
using Npgsql;
using StudentApi.Models;

namespace StudentApi.Repositories;

public interface IStudentRepository
{
    Task<Student?> GetByIdAsync(int id);
}

public class StudentRepository(NpgsqlDataSource dataSource) : IStudentRepository
{
    private readonly NpgsqlDataSource _dataSource = dataSource ?? throw new ArgumentNullException(nameof(dataSource));

    public async Task<Student?> GetByIdAsync(int id)
    {
        await using var connection = await _dataSource.OpenConnectionAsync();
        var sql = @"
            SELECT id AS Id, name AS Name, age AS Age, email AS Email, major AS Major,
                   enrollment_date AS EnrollmentDate, gpa AS GPA
            FROM students
            WHERE id = @Id";
        var student = await connection.QueryFirstOrDefaultAsync<Student>(sql, new { Id = id });
        return student;
    }
}
