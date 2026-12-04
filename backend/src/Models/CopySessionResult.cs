namespace MyUAAcademiaB.Models
{
    public record CopySessionResult(ReviewResult Result, int Copied, int WithoutProfessor, IReadOnlyList<string> Skipped);
}