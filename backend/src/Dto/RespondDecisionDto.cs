using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Dto
{
    public class RespondDecisionDto
    {
        public required string Title { get; init; }
        public required ApplicationStatus Status { get; init; }
    }
}
