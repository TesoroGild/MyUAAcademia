using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Models
{
    public class Person
    {
        public DateOnly BirthDay { get; set; }
        public LegalStatus LegalStatus { get; set; }
        public string FirstName { get; set; }
        public bool IsValidated { get; set; } = false;
        public string LastName { get; set; }
        public int? Nas { get; set; }
        public string Nationality { get; set; }
        public string PersonalEmail { get; set; }
        public string PhoneNumber { get; set; }
        public string ProfessionalEmail { get; set; }
        public string Pwd { get; set; }
        public char Sexe { get; set; }
        public string StreetAddress { get; set; }
        public UserRole UserRole { get; set; }
        public bool IsDemo { get; set; } = false;
    }
}
