using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Models
{
    public class UserProgramEnrollment
    {
        public string PermanentCode { get; set; }
        public Users Student { get; set; }

        public string Title { get; set; }
        public Programs Programs { get; set; }

        public DateTime? EnrollmentDate { get; set; }

        public DateOnly? EndDateEstimate { get; set; }

        public DateOnly? RealEndDate { get; set; }

        public bool HasFinished { get; set; } = false;

        public ApplicationStatus Status { get; set; } = ApplicationStatus.Pending;
        public DateTime AppliedAt { get; set; }
        public string? ReviewedByCode { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? RefusalReason { get; set; }
        public DateTime? RespondedAt { get; set; }
        public string? AppliedByCode { get; set; }
    }
}