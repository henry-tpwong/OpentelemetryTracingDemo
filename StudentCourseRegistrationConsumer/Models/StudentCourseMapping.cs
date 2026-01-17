using System.Text.Json.Serialization;

namespace StudentCourseRegistrationConsumer.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EnrollmentStatus
{
    ENROLLED,
    COMPLETED,
    DROPPED
}

public class StudentCourseMapping
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public DateTime EnrollmentDate { get; set; }
    public decimal? Grade { get; set; }
    public EnrollmentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
