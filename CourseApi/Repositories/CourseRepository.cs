using CourseApi.Models;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;

namespace CourseApi.Repositories;

public interface ICourseRepository
{
    Task<Course?> GetByIdAsync(int id);
    Task<IEnumerable<Course>> GetCoursesByIdsAsync(List<int> ids);
    Task InsertAuditAsync(IEnumerable<int> ids);
}

public sealed class CourseRepository(SqlConnection sqlConnection) : ICourseRepository
{
    public async Task<Course?> GetByIdAsync(int id)
    {
        var sql = @"
            SELECT id AS Id, code AS Code, name AS Name, description AS Description,
                   credits AS Credits, instructor AS Instructor, department AS Department,
                   start_date AS StartDate, end_date AS EndDate, max_students AS MaxStudents,
                   current_students AS CurrentStudents, is_active AS IsActive, price AS Price
            FROM courses
            WHERE id = @Id";
        var course = await sqlConnection.QueryFirstOrDefaultAsync<Course>(sql, new { Id = id });
        return course;
    }

    public async Task<IEnumerable<Course>> GetCoursesByIdsAsync(List<int> ids)
    {
        if (ids == null || ids.Count == 0)
            return Enumerable.Empty<Course>();

        // Create table-valued parameter
        var courseIdsTable = new DataTable();
        courseIdsTable.Columns.Add("CourseId", typeof(int));

        foreach (var id in ids)
        {
            courseIdsTable.Rows.Add(id);
        }

        var parameters = new DynamicParameters();
        parameters.Add("@CourseIds", courseIdsTable.AsTableValuedParameter("CourseIdList"));

        // Execute stored procedure
        var result = await sqlConnection.QueryAsync<Course>(
            "GetCoursesByIds",
            parameters,
            commandType: CommandType.StoredProcedure
        );

        return result;
    }

    public async Task InsertAuditAsync(IEnumerable<int> ids)
    {
        const string auditSql = @"
            INSERT INTO dbo.course_query_audit
                (course_id, query_time)
            VALUES
                (@course_id, SYSUTCDATETIME());
        ";

        var parameters = ids.Select(id => new
        {
            course_id = id
        });

        await sqlConnection.ExecuteAsync(auditSql, parameters);
    }
}
