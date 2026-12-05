using MyUAAcademiaB.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MyUAAcademiaB.Models
{
    // Tous les champs sont facultatifs sauf PermanentCode : absent ou null = inchangé
    public class SStudentEltToUpdate
    {
        public string PermanentCode { get; set; }

        // Coordonnées (étudiant et personnel)
        [RegularExpression(@"^\+[1-9]\d{6,14}$", ErrorMessage = "Numéro de téléphone invalide (format international, ex. +15145550123).")]
        public string? PhoneNumber { get; set; }

        [Range(100000000, 999999999, ErrorMessage = "Le NAS doit contenir 9 chiffres.")]
        public int? Nas { get; set; }

        public string? StreetAddress { get; set; }

        public string? PersonalEmail { get; set; }

        // Étudiant seulement
        public string? Pwd { get; set; }

        // Identité (personnel seulement ; un étudiant qui en change un reçoit 403)
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public DateOnly? BirthDay { get; set; }
        public char? Sexe { get; set; }
        public string? Nationality { get; set; }
        public LegalStatus? LegalStatus { get; set; }

        // Rempli par le contrôleur quand le nom change ; jamais lu depuis la requête
        [JsonIgnore]
        public string? NewProfessionalEmail { get; set; }
    }
}
