using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Dto
{
    public class ClasseCourse1Dto
    {
        public int? Id { get; set; }
        public string permanentCode { get; set; }
        public string grade { get; set; }
        public Mention mention { get; set; }
        public string CourseSigle { get; set; }
    }
}