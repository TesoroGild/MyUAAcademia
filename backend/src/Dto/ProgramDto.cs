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

        public bool IsEnrolled { get; set; }

        public bool HasFinished { get; set; }
    }
}
