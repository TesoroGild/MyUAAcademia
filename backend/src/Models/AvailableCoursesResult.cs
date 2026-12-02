namespace MyUAAcademiaB.Models
{
    public record AvailableCoursesResult(ReviewResult Result, ICollection<ClasseCoursesName> Courses);
}