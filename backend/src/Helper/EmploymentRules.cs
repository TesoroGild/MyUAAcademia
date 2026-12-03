using MyUAAcademiaB.Enums;
using System.Globalization;

namespace MyUAAcademiaB.Helper
{
    // Règles de dates des attributions (dates réelles, bornes incluses). « Aujourd'hui » en heure de Toronto.
    public static class EmploymentRules
    {
        public const int GraceDays = 30;
        private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-CA");

        public static AssignmentStatus Status(DateOnly start, DateOnly? end, DateOnly today)
        {
            if (today < start) return AssignmentStatus.Upcoming;
            if (end is null || today <= end.Value) return AssignmentStatus.Active;
            if (today <= end.Value.AddDays(GraceDays)) return AssignmentStatus.Grace;
            return AssignmentStatus.Ended;
        }

        // Chevauchement sur les dates réelles, sans la grâce : une attribution peut commencer pendant la grâce de la précédente
        public static bool Overlaps(DateOnly aStart, DateOnly? aEnd, DateOnly bStart, DateOnly? bEnd) =>
            aStart <= (bEnd ?? DateOnly.MaxValue) && bStart <= (aEnd ?? DateOnly.MaxValue);

        public static string? CheckDates(DateOnly start, DateOnly? end) =>
            end.HasValue && end.Value < start
                ? "La date de fin doit être postérieure ou égale à la date de début."
                : null;

        public static string Period(DateOnly start, DateOnly? end) =>
            end.HasValue
                ? $"du {start.ToString("d MMMM yyyy", Fr)} au {end.Value.ToString("d MMMM yyyy", Fr)}"
                : $"à partir du {start.ToString("d MMMM yyyy", Fr)}, sans date de fin";
    }
}
