using System.ComponentModel.DataAnnotations;

namespace StudentApi.Models;

public class EnrollRequest
{
    [Required]
    [Range(1, int.MaxValue)]
    public int StudentId { get; set; }

    [Required]
    [Range(1, int.MaxValue)]
    public int CourseId { get; set; }

    [Required]
    [Range(0, 100)]
    public decimal Grade { get; set; }
}
