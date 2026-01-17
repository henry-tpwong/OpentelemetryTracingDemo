namespace CourseApi.Models;

public class Course
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string Instructor { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int MaxStudents { get; set; }
    public int CurrentStudents { get; set; } = 0;
    public bool IsActive { get; set; } = true;
    public decimal Price { get; set; }
    public int AvailableSeats => MaxStudents - CurrentStudents;
    public bool IsFull => CurrentStudents >= MaxStudents;
    public bool IsOpenForEnrollment => IsActive && !IsFull && DateTime.Now < EndDate;
}