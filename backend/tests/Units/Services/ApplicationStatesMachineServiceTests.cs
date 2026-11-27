using FluentAssertions;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Services;

namespace units.Services
{
    public class ApplicationStatesMachineServiceTests
    {

        public ApplicationStatesMachineServiceTests() { }

        [Fact]
        public void OnlyTheFourDocumentedTransitionsAreAllowed()
        {
            var expected = new HashSet<(ApplicationActor, ApplicationStatus, ApplicationStatus)>
            {
                (ApplicationActor.Admin, ApplicationStatus.Pending, ApplicationStatus.Accepted),
                (ApplicationActor.Admin, ApplicationStatus.Pending, ApplicationStatus.Refused),
                (ApplicationActor.Student, ApplicationStatus.Accepted, ApplicationStatus.Enrolled),
                (ApplicationActor.Student, ApplicationStatus.Accepted, ApplicationStatus.Declined),
            };

            foreach (var actor in Enum.GetValues<ApplicationActor>())
                foreach (var from in Enum.GetValues<ApplicationStatus>())
                    foreach (var to in Enum.GetValues<ApplicationStatus>())
                        ApplicationStateMachine.CanTransition(actor, from, to)
                            .Should().Be(expected.Contains((actor, from, to)), $"{actor}: {from} -> {to}");
        }
    }
}
