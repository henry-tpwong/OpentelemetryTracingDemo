namespace StudentApi.Models;

public class CourseRegistrationEvent
{
    public int StudentId { get; set; }

    public int CourseId { get; set; }

    public decimal Grade { get; set; }

    public DateTime RegistrationTime { get; set; }

    public string RegistrationSource { get; set; } = "StudentCourseRegistrationConsumer";
    public string CorrelationId { get; set; }

    public CourseRegistrationEvent()
    {
        RegistrationTime = DateTime.UtcNow;
    }

    public CourseRegistrationEvent(int studentId, int courseId, decimal grade)
        : this()
    {
        StudentId = studentId;
        CourseId = courseId;
        Grade = grade;
    }
}
