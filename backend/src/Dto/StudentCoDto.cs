using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Dto
{
    public class StudentCoDto
    {
        public string PermanentCode { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public UserRole UserRole { get; set; }
        public bool NeedsProgramChoice { get; set; }
    }
}
