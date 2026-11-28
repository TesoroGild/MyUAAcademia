using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Services
{
    public static class ApplicationRules
    {
        public const int MaxApplications = 3;

        public static bool HasPathForward(IEnumerable<ApplicationStatus> statuses) =>
            statuses.Any(s => s is ApplicationStatus.Enrolled or ApplicationStatus.Accepted or ApplicationStatus.Pending);

        public static bool CountsTowardLimit(ApplicationStatus status, bool hasFinished) =>
            !hasFinished && status is ApplicationStatus.Pending
                                   or ApplicationStatus.Accepted
                                   or ApplicationStatus.Enrolled;
    }
}
