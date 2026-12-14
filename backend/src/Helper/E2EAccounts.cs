using MyUAAcademiaB.Data;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Helper
{
    // Compte admin réel (non démo) pour les tests E2E de bout en bout : les comptes démo ne peuvent pas créer le catalogue
    // (salles, cours, séances), sans lequel inscription, facture, paiement et notes sont impossibles à tester.
    // Trois verrous : environnement Testing seulement (ignoré en Production, même si le réglage y est défini),
    // Seed__E2EAccounts=true, et un mot de passe fourni par Seed__E2EAdminPassword (jamais dans le code ni le dépôt).
    public static class E2EAccounts
    {
        public const string AdminCode = "E2E-ADM-001";
        public const string EnabledKey = "Seed:E2EAccounts";
        public const string PasswordKey = "Seed:E2EAdminPassword";

        // Renvoie un message à journaliser, ou null s'il n'y a rien à dire
        public static string? Apply(DataContext db, IAuthService authService, IConfiguration config, IHostEnvironment env)
        {
            if (!config.GetValue<bool>(EnabledKey)) return null;

            if (!env.IsEnvironment("Testing"))
                return $"{EnabledKey} ignoré hors de l'environnement Testing : aucun compte E2E créé.";

            // Un compte faible créé en silence serait pire qu'un démarrage refusé
            var password = config[PasswordKey];
            if (string.IsNullOrWhiteSpace(password) || !PasswordPolicy.IsValid(password))
                throw new InvalidOperationException($"{PasswordKey} manquant ou invalide : {PasswordPolicy.Message}");

            if (db.Employees.Any(e => e.Code == AdminCode)) return null;

            db.Employees.Add(new Employees
            {
                Code = AdminCode,
                LegalStatus = LegalStatus.Citizen,
                BirthDay = new DateOnly(1990, 1, 1),
                FirstName = "E2E",
                LastName = "Admin",
                CreatedAt = DateTime.UtcNow,
                Nas = 909000001,   // hors des plages du seed démo (9000000xx employés, 91xxxxxxx étudiants)
                Nationality = "Canadian",
                PersonalEmail = "e2e.admin@e2e.invalid",
                ProfessionalEmail = "e2e.admin.staff@e2e.invalid",
                PhoneNumber = "+15145559901",
                Pwd = authService.HashPassword(AdminCode, password),
                Sexe = 'M',
                StreetAddress = "1 rue des Tests",
                UserRole = UserRole.Admin,
                IsDemo = false
            });
            db.SaveChanges();
            return $"Compte {AdminCode} créé pour les tests E2E (environnement Testing).";
        }
    }
}
