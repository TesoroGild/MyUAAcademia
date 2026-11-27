using FluentAssertions;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Services;

namespace units.Services
{
    public class DossierStatusCalculatorTests
    {
        [Theory]
        [InlineData(0, 0, 0, 0, 0, null)]                          // aucune candidature
        [InlineData(1, 0, 0, 0, 0, DossierStatus.ToProcess)]
        [InlineData(1, 0, 0, 1, 0, DossierStatus.ToProcess)]       // pending + refused
        [InlineData(1, 1, 0, 0, 0, DossierStatus.ToProcess)]
        [InlineData(0, 0, 0, 1, 0, DossierStatus.Refused)]
        [InlineData(0, 0, 0, 3, 0, DossierStatus.Refused)]
        [InlineData(0, 1, 0, 1, 0, DossierStatus.Admitted)]
        [InlineData(0, 0, 1, 0, 0, DossierStatus.Admitted)]
        [InlineData(0, 0, 1, 1, 0, DossierStatus.Admitted)]
        [InlineData(0, 0, 0, 0, 1, DossierStatus.Admitted)]        // tout décliné : reste "admitted" selon la spec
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
    }
}
