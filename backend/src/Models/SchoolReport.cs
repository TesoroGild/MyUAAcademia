using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Models
{
    public class SchoolReport
    {
        public DateTime? Starting { get; set; }

        public DateTime? DateOfEnd { get; set; }

        public string? PermanentCode { get; set; }

        public double? Grade { get; set; }

        public Mention? Mention { get; set; }

        public string? Sigle { get; set; }

        public string? FullName { get; set; }

        public int Credits { get; set; }

        public string? SessionCourse { get; set; }

        public string? YearCourse { get; set; }
    }
}
