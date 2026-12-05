using MyUAAcademiaB.Dto;

namespace MyUAAcademiaB.Models
{
    public record AssignmentResult(ReviewResult Result, AssignmentDto? Assignment = null);
}
