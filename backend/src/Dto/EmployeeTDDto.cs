using MyUAAcademiaB.Enums;
using System.ComponentModel.DataAnnotations;

namespace MyUAAcademiaB.Dto
{
    public class EmployeeTDDto
    {
        public string BirthDay { get; set; }
        public string Code { get; set; }
        // Poste affiché (rempli par le contrôleur) : l'attribution en cours, grâce comprise, sinon la plus récente.
        // Null quand l'employé n'a aucune attribution (l'admin, par exemple).
        public string? Contracts { get; set; }            // code du poste
        public string? DateOfTakingOffice { get; set; }   // date réelle de début de l'attribution, yyyy-MM-dd
        public string? Department { get; set; }
        [RegularExpression(@"^\+[1-9]\d{6,14}$", ErrorMessage = "Numéro de téléphone invalide (format international, ex. +15145550123).")]
        public string? PhoneNumber { get; set; }
        public string ProfessionalEmail { get; set; }
        public string? Faculty { get; set; }
        public string FirstName { get; set; }
        public string? Job { get; set; }                  // intitulé du poste (JobTitle)
        public OfferType? TypeOfOffer { get; set; }
        public EmploymentType? TypeOfEmployment { get; set; }
        public string LastName { get; set; }
        public UserRole UserRole { get; set; }
        public char Sexe { get; set; }
        public LegalStatus UserStatus { get; set; }
        public string? Nationality { get; set; }
        public string? PersonalEmail { get; set; }
        public string? StreetAddress { get; set; }

        // État (spec « accès des employés », §4)
        public bool IsSuspended { get; set; }
        public bool IsOnDuty { get; set; }    // en poste : un contrat en cours, sans la grâce (l'admin : toujours)
        public bool HasAccess { get; set; }   // règle complète de connexion : pas suspendu, et admin ou contrat en cours (grâce comprise)
        public bool IsDemo { get; set; }
    }
}
