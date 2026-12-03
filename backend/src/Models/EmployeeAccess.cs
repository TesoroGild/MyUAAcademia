using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Models
{
    // Résultat de la règle d'accès d'un employé : refus (code 403 et message) ou rôle de la session
    public record EmployeeAccess(string? DeniedCode, string? Message, UserRole Role)
    {
        public bool IsDenied => DeniedCode != null;
    }
}
