using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Services
{
    public static class ApplicationRules
    {
        public const int MaxApplications = 3;

        public static bool NeedsProgramChoice(IEnumerable<ApplicationStatus> statuses)
        {
            var l = statuses.ToList();
            return l.Contains(ApplicationStatus.Accepted) && !l.Contains(ApplicationStatus.Enrolled);
        }

        // Après une réponse, l'étudiant doit garder une voie : inscrit, accepté, ou en attente de décision.
        public static bool HasPathForward(IEnumerable<ApplicationStatus> statuses) =>
            statuses.Any(s => s is ApplicationStatus.Enrolled or ApplicationStatus.Accepted or ApplicationStatus.Pending);

        // Règle de login de la spec : refusé si tout est Pending ou Refused.
        // Aucune candidature : autorisé (comportement actuel, voir ma question en bas).
        public static bool CanLogin(ApplicationCountsDto c) =>
            c.Total == 0 || c.Accepted + c.Enrolled + c.Declined > 0;
    }
}
