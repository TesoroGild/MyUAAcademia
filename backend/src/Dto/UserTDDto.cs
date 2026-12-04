using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MyUAAcademiaB.Dto
{
    public class UserTDDto
    {
        public string FirstName { get; set; }

        public string LastName { get; set; }

        public string PersonalEmail { get; set; }

        public string PermanentCode { get; set; }

        public string ProfessionalEmail { get; set; }

        public string Nationality { get; set; }

        public char Sexe { get; set; }

        public UserRole UserRole { get; set; }

        public string? Department { get; set; }

        public string? Faculty { get; set; }

        public string? LvlDegree { get; set; }

        [RegularExpression(@"^\+[1-9]\d{6,14}$", ErrorMessage = "Numéro de téléphone invalide (format international, ex. +15145550123).")]
        public string? PhoneNumber { get; set; }

        public DateOnly BirthDay { get; set; }

        public int? Nas { get; set; }

        public string StreetAddress { get; set; }

        public LegalStatus? LegalStatus { get; set; }

        public bool IsDemo { get; set; }

        [JsonConverter(typeof(CamelCaseEnumConverter<DossierStatus>))]
        public DossierStatus? DossierStatus { get; set; }
        public ApplicationCountsDto? Counts { get; set; }
        public List<StudentProgramSummaryDto>? Programs { get; set; }
    }
}
