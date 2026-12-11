using MyUAAcademiaB.Data;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;

namespace MyUAAcademiaB.Helper
{
    // Compte admin (institutionnel) : son mot de passe ne passe ni par « Mot de passe oublié » ni par l'interface.
    // Il se change par la configuration : AdminPassword__Code et AdminPassword__NewPassword, lus au démarrage.
    // Une fois le changement fait, retirer AdminPassword__NewPassword (sinon il est réappliqué à chaque démarrage).
    public static class AdminPasswordBootstrap
    {
        public const string Section = "AdminPassword";

        // null : rien à faire ; sinon, le résultat à journaliser (jamais le mot de passe)
        public static (bool Applied, string Message)? Apply(DataContext db, IAuthService authService, IConfiguration config)
        {
            var code = config[$"{Section}:Code"];
            var newPassword = config[$"{Section}:NewPassword"];

            if (string.IsNullOrWhiteSpace(newPassword)) return null;

            if (string.IsNullOrWhiteSpace(code))
                return (false, "AdminPassword : NewPassword défini sans Code, rien n'a été changé.");

            var admin = db.Employees.FirstOrDefault(e => e.Code == code);
            if (admin is not { UserRole: UserRole.Admin, IsDemo: false })
                return (false, $"AdminPassword : {code} n'est pas un compte admin réel, rien n'a été changé.");

            if (!PasswordPolicy.IsValid(newPassword))
                return (false, $"AdminPassword : {PasswordPolicy.Message} Rien n'a été changé.");

            admin.Pwd = authService.HashPassword(admin.Code!, newPassword);
            db.SaveChanges();

            return (true, $"AdminPassword : mot de passe de {code} mis à jour. Retirez AdminPassword__NewPassword de la configuration.");
        }
    }
}
