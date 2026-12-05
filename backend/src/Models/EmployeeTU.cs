using MyUAAcademiaB.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MyUAAcademiaB.Models
{
    // Fiche employé modifiée par l'admin. Tous les champs sont facultatifs sauf Code : absent ou null = inchangé.
    // Pas de mot de passe ici (réinitialisation seulement), ni de poste ou département (ils relèvent du contrat).
    public class EmployeeTU
    {
        public string Code { get; set; }

        public string? FirstName { get; set; }

        public string? LastName { get; set; }

        public DateOnly? BirthDay { get; set; }

        public char? Sexe { get; set; }

        public string? Nationality { get; set; }

        public LegalStatus? LegalStatus { get; set; }

        [RegularExpression(@"^\+[1-9]\d{6,14}$", ErrorMessage = "Numéro de téléphone invalide (format international, ex. +15145550123).")]
        public string? PhoneNumber { get; set; }

        public string? StreetAddress { get; set; }

        public string? PersonalEmail { get; set; }

        [Range(100000000, 999999999, ErrorMessage = "Le NAS doit contenir 9 chiffres.")]
        public int? Nas { get; set; }

        // Rempli par le contrôleur quand le nom change ; jamais lu depuis la requête
        [JsonIgnore]
        public string? NewProfessionalEmail { get; set; }
    }
}
