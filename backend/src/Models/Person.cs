using MyUAAcademiaB.Enums;
using System.ComponentModel.DataAnnotations;

namespace MyUAAcademiaB.Models
{
    public class Person
    {
        public DateOnly BirthDay { get; set; }
        public LegalStatus LegalStatus { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public int? Nas { get; set; }
        public string Nationality { get; set; }
        public string PersonalEmail { get; set; }
        [RegularExpression(@"^\+[1-9]\d{6,14}$", ErrorMessage = "Numéro de téléphone invalide (format international, ex. +15145550123).")]
        public string PhoneNumber { get; set; }
        public string ProfessionalEmail { get; set; }
        public string Pwd { get; set; }
        public char Sexe { get; set; }
        public string StreetAddress { get; set; }
        public UserRole UserRole { get; set; }
        public bool IsDemo { get; set; } = false;
    }
}
