using System.ComponentModel.DataAnnotations;

namespace MyUAAcademiaB.Helper
{
    // Règles communes aux profils étudiant et employé (création et modification), alignées avec le front
    public static class ProfileRules
    {
        public const int StudentMinAge = 16;
        public const int EmployeeMinAge = 18;
        public const int MaxAge = 100;
        public const string AllowedSexes = "FMO-";

        // Âge révolu : on a N ans le jour de son anniversaire.
        // Né un 29 février : l'anniversaire tombe le 1er mars les années non bissextiles.
        public static int AgeOn(DateOnly birthDay, DateOnly today)
        {
            var age = today.Year - birthDay.Year;
            if (today < AddYearsLeapSafe(birthDay, age)) age--;
            return age;
        }

        private static DateOnly AddYearsLeapSafe(DateOnly birthDay, int years)
        {
            var year = birthDay.Year + years;
            if (birthDay.Month == 2 && birthDay.Day == 29 && !DateTime.IsLeapYear(year))
                return new DateOnly(year, 3, 1);
            return new DateOnly(year, birthDay.Month, birthDay.Day);
        }

        // Bornes incluses : minAge accepté le jour de l'anniversaire, MaxAge accepté jusqu'à la veille de MaxAge + 1
        public static string? CheckBirthDay(DateOnly birthDay, DateOnly today, int minAge)
        {
            if (birthDay > today) return "La date de naissance ne peut pas être dans le futur.";
            var age = AgeOn(birthDay, today);
            if (age < minAge) return $"L'âge minimum est de {minAge} ans.";
            if (age > MaxAge) return $"L'âge maximum est de {MaxAge} ans.";
            return null;
        }

        public static string? CheckSexe(char? sexe) =>
            sexe.HasValue && !AllowedSexes.Contains(sexe.Value) ? "Sexe invalide (F, M, O ou -)." : null;

        public static string? CheckPersonalEmail(string? email) =>
            !string.IsNullOrWhiteSpace(email) && !new EmailAddressAttribute().IsValid(email.Trim())
                ? "Courriel personnel invalide." : null;

        // Champ texte envoyé et différent de la valeur en base (espaces de bord ignorés, casse comprise)
        public static bool Differs(string? sent, string? current) =>
            !string.IsNullOrWhiteSpace(sent) && sent.Trim() != (current ?? "").Trim();

        public static bool Differs<T>(T? sent, T current) where T : struct =>
            sent.HasValue && !EqualityComparer<T>.Default.Equals(sent.Value, current);

        // Valeur retenue : celle envoyée si elle est renseignée, sinon la valeur actuelle
        public static string Pick(string? sent, string current) =>
            string.IsNullOrWhiteSpace(sent) ? current : sent.Trim();
    }
}
