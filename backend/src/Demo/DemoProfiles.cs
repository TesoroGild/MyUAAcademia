using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Demo
{
    // Le profil d'origine de chaque compte démo : le seed le crée, la remise à zéro le rétablit
    // (un visiteur peut changer l'adresse, le téléphone ou l'état civil d'un compte démo).
    public static class DemoProfiles
    {
        public const string Address = "1 rue Demo, Montréal, QC";
        public const string Phone = "5140000000";

        // Rôle du code démo (« admin » → Admin…), pour les comptes du personnel
        public static readonly Dictionary<string, UserRole> EmployeeRoles = new()
        {
            ["admin"] = UserRole.Admin,
            ["director"] = UserRole.Director,
            ["secretary"] = UserRole.Secretary,
            ["professor"] = UserRole.Professor
        };

        // Le nom de famille dérive du code : e-mails uniques (admin001@demo.ca…)
        public static void ApplyEmployee(Employees e, UserRole role)
        {
            var lastName = $"{role}{e.Code![^3..]}";
            e.FirstName = "Demo";
            e.LastName = lastName;
            e.BirthDay = new DateOnly(1990, 1, 1);
            e.LegalStatus = LegalStatus.Citizen;
            e.Nationality = "Canadian";
            e.PersonalEmail = $"{lastName.ToLower()}@demo.ca";
            e.ProfessionalEmail = $"{lastName.ToLower()}.demo@myua.ca";
            e.PhoneNumber = Phone;
            e.Sexe = 'M';
            e.StreetAddress = Address;
            e.UserRole = role;
            e.IsSuspended = false;
        }

        public static void ApplyStudent(Users u)
        {
            var suffix = u.PermanentCode![^3..];
            u.FirstName = "Demo";
            u.LastName = $"Student{suffix}";
            u.BirthDay = new DateOnly(2004, 6, 15);
            u.LegalStatus = LegalStatus.Citizen;
            u.Nationality = "Canadian";
            u.PersonalEmail = $"student{suffix}@demo.ca";
            u.ProfessionalEmail = $"student{suffix}.demo@myua.ca";
            u.PhoneNumber = Phone;
            u.Sexe = '-';
            u.StreetAddress = Address;
            u.UserRole = UserRole.Student;
        }

        public static void ApplyApplicant(Users u, string firstName)
        {
            var code = u.PermanentCode!.ToLower();
            u.FirstName = firstName;
            u.LastName = "Exemple";
            u.BirthDay = new DateOnly(2005, 5, 5);
            u.LegalStatus = LegalStatus.Citizen;
            u.Nationality = "Canadian";
            u.PersonalEmail = $"{code}@example.com";
            u.ProfessionalEmail = $"{code}.pro@example.com";
            u.PhoneNumber = Phone;
            u.Sexe = '-';
            u.StreetAddress = "1 rue Démo, Montréal, QC";
            u.UserRole = UserRole.Student;
        }
    }
}
