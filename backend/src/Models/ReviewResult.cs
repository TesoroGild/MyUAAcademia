using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Models
{
    public record ReviewResult(ReviewOutcome Outcome, string? Message = null, string? Code = null);
}
