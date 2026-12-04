using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Dto
{
    public class ProgramDto
    {
        public string Title { get; set; }

        public string ProgramName { get; set; }

        public string Descriptions { get; set; }

        public Grade Grade { get; set; }

        public string Department { get; set; }

        public string Faculty { get; set; }

        public string EmployeeCode { get; set; }

        public ApplicationStatus? Status { get; set; }
        public DateTime? AppliedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public DateTime? RespondedAt { get; set; }
        public string? RefusalReason { get; set; }

        public bool HasFinished { get; set; }
    }
}
