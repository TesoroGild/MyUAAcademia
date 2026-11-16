using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Dto
{
    public class VerifiedUserDto
    {
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public UserRole UserRole { get; set; }
        public string UserCode { get; set; }
    }
}
