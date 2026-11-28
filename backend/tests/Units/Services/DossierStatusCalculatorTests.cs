using FluentAssertions;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Services;

namespace units.Services
{
    public class DossierStatusCalculatorTests
    {
        [Theory]
        [InlineData(0, 0, 0, 0, 0, DossierStatus.None)]
        [InlineData(1, 0, 0, 0, 0, DossierStatus.ToProcess)]
        [InlineData(1, 0, 0, 1, 0, DossierStatus.ToProcess)]
        [InlineData(1, 1, 0, 0, 0, DossierStatus.ToProcess)]
        [InlineData(0, 0, 0, 1, 0, DossierStatus.Refused)]
        [InlineData(0, 0, 0, 3, 0, DossierStatus.Refused)]
        [InlineData(0, 1, 0, 1, 0, DossierStatus.Admitted)]
        [InlineData(0, 0, 1, 0, 0, DossierStatus.Admitted)]
        [InlineData(0, 0, 1, 1, 0, DossierStatus.Admitted)]
        [InlineData(0, 0, 0, 0, 1, DossierStatus.Admitted)]
        public void Compute_ReturnsExpected(int pending, int accepted, int enrolled, int refused, int declined, DossierStatus? expected)
        {
            var c = new ApplicationCountsDto
            {
                Pending = pending,
                Accepted = accepted,
                Enrolled = enrolled,
                Refused = refused,
                Declined = declined,
                Total = pending + accepted + enrolled + refused + declined
            };
            DossierStatusCalculator.Compute(c).Should().Be(expected);
        }

        [Theory]
        [InlineData(0, 0, 1, 0, 0, StudentPhase.Active)]
        [InlineData(1, 0, 1, 0, 0, StudentPhase.Active)]
        [InlineData(0, 1, 1, 0, 0, StudentPhase.Active)]
        [InlineData(0, 1, 0, 0, 0, StudentPhase.Choosing)]
        [InlineData(1, 1, 0, 0, 0, StudentPhase.Choosing)]
        [InlineData(1, 0, 0, 0, 0, StudentPhase.Waiting)]
        [InlineData(1, 0, 0, 1, 0, StudentPhase.Waiting)]
        [InlineData(0, 0, 0, 1, 0, StudentPhase.Refused)]
        [InlineData(0, 0, 0, 0, 1, StudentPhase.Refused)]
        [InlineData(0, 0, 0, 0, 0, StudentPhase.None)]
        public void ComputePhase_ReturnsExpected(int pending, int accepted, int enrolled, int refused, int declined, StudentPhase expected)
        {
            var c = new ApplicationCountsDto
            {
                Pending = pending,
                Accepted = accepted,
                Enrolled = enrolled,
                Refused = refused,
                Declined = declined,
                Total = pending + accepted + enrolled + refused + declined
            };
            DossierStatusCalculator.ComputePhase(c).Should().Be(expected);
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(1, true)]
        public void HasPendingResponse_TrueOnlyWithAcceptedApplication(int accepted, bool expected) =>
            DossierStatusCalculator.HasPendingResponse(new ApplicationCountsDto { Accepted = accepted, Total = accepted })
                .Should().Be(expected);

        [Theory]
        [InlineData(ApplicationStatus.Pending, false, true)]
        [InlineData(ApplicationStatus.Accepted, false, true)]
        [InlineData(ApplicationStatus.Enrolled, false, true)]
        [InlineData(ApplicationStatus.Enrolled, true, false)]
        [InlineData(ApplicationStatus.Refused, false, false)]
        [InlineData(ApplicationStatus.Declined, false, false)]
        public void CountsTowardLimit_Rules(ApplicationStatus status, bool hasFinished, bool expected) =>
            ApplicationRules.CountsTowardLimit(status, hasFinished).Should().Be(expected);
    }
}
