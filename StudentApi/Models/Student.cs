using CourseApi.Models;

namespace StudentApi.Models;

public class Student
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Age { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Major { get; set; } = string.Empty;
    public DateTime EnrollmentDate { get; set; }
    public decimal GPA { get; set; }
}

public class StudentEntrollCourse : Student
{
    public IEnumerable<Course?> Courses { get; set; } = [];
}
