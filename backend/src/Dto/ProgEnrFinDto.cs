using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Dto
{
    public class ProgEnrFinDto
    {
        public string Title { get; set; }
        public ApplicationStatus Status { get; set; }
        public DateTime AppliedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public DateTime? RespondedAt { get; set; }
        public string? RefusalReason { get; set; }
        public bool HasFinished { get; set; }
    }
}
