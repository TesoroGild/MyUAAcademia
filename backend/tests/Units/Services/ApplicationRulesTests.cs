using FluentAssertions;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Services;

namespace units.Services
{
    public class ApplicationRulesTests
    {
        [Theory]
        [InlineData(ApplicationStatus.Pending, false, true)]
        [InlineData(ApplicationStatus.Accepted, false, true)]
        [InlineData(ApplicationStatus.Enrolled, false, true)]
        [InlineData(ApplicationStatus.Enrolled, true, false)]
        [InlineData(ApplicationStatus.Refused, false, false)]
        [InlineData(ApplicationStatus.Declined, false, false)]
        public void CountsTowardLimit_Rules(ApplicationStatus status, bool hasFinished, bool expected) =>
            ApplicationRules.CountsTowardLimit(status, hasFinished).Should().Be(expected);

        [Theory]
        [InlineData(ApplicationStatus.Pending, true)]
        [InlineData(ApplicationStatus.Accepted, true)]
        [InlineData(ApplicationStatus.Enrolled, true)]
        [InlineData(ApplicationStatus.Refused, false)]
        [InlineData(ApplicationStatus.Declined, false)]
        public void HasPathForward_SingleStatus(ApplicationStatus status, bool expected) =>
            ApplicationRules.HasPathForward(new[] { status }).Should().Be(expected);

        [Fact]
        public void HasPathForward_NoApplication_ReturnsFalse() =>
            ApplicationRules.HasPathForward(Array.Empty<ApplicationStatus>()).Should().BeFalse();
    }
}