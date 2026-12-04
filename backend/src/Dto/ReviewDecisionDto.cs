using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Dto
{
    public class ReviewDecisionDto
    {
        public required string Title { get; init; }
        public required ApplicationStatus Status { get; init; }
        public string? Reason { get; init; }
    }
}
