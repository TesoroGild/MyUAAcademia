using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Dto
{
    public class StudentProgramSummaryDto
    {
        public string Title { get; set; }
        public string? ProgramName { get; set; }
        public Grade? Grade { get; set; }
        public string? Faculty { get; set; }
        public string? Department { get; set; }
        public ApplicationStatus Status { get; set; }
        public bool HasFinished { get; set; }
    }
}