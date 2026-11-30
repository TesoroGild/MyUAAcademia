using System.ComponentModel.DataAnnotations;

namespace MyUAAcademiaB.Models
{
    public class EmployeeTU
    {
        public string Code { get; set; }

        public string FirstName { get; set; }

        public string LastName { get; set; }

        [RegularExpression(@"^\+[1-9]\d{6,14}$", ErrorMessage = "Numéro de téléphone invalide (format international, ex. +15145550123).")]
        public string? PhoneNumber { get; set; }

        public string? Pwd { get; set; }
    }
}
