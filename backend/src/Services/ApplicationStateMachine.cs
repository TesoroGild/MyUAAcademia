using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Services
{
    public static class ApplicationStateMachine
    {
        private static readonly Dictionary<(ApplicationActor, ApplicationStatus), ApplicationStatus[]> Allowed = new()
        {
            [(ApplicationActor.Admin, ApplicationStatus.Pending)] = [ApplicationStatus.Accepted, ApplicationStatus.Refused],
            [(ApplicationActor.Student, ApplicationStatus.Accepted)] = [ApplicationStatus.Enrolled, ApplicationStatus.Declined],
        };

        public static bool CanTransition(ApplicationActor actor, ApplicationStatus from, ApplicationStatus to) =>
            Allowed.TryGetValue((actor, from), out var targets) && targets.Contains(to);
    }
}
