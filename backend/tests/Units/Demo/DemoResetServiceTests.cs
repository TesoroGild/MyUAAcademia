using FluentAssertions;
using MyUAAcademiaB.Demo;

namespace units
{
    public class DemoResetServiceTests
    {
        private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");

        // Heure de Toronto au moment du prochain passage
        private static DateTime NextRunInToronto(DateTimeOffset now) =>
            TimeZoneInfo.ConvertTime(now + DemoResetService.DelayUntilNextRun(now, Toronto), Toronto).DateTime;

        [Theory]
        [InlineData("2026-12-15T17:00:00Z", "2026-12-16T03:00:00")]   // après-midi : la nuit suivante
        [InlineData("2026-12-16T07:30:00Z", "2026-12-16T03:00:00")]   // 2 h 30 à Toronto : dans une demi-heure
        [InlineData("2026-12-16T08:00:00Z", "2026-12-17T03:00:00")]   // 3 h pile : le passage vient d'avoir lieu
        [InlineData("2027-03-14T05:00:00Z", "2027-03-14T03:00:00")]   // nuit du passage à l'heure d'été (2 h → 3 h)
        [InlineData("2027-11-07T05:30:00Z", "2027-11-07T03:00:00")]   // nuit du retour à l'heure normale (2 h → 1 h)
        public void DelayUntilNextRun_LandsOnThreeInTheMorningInToronto(string now, string expected)
        {
            var at = DateTimeOffset.Parse(now);

            NextRunInToronto(at).Should().Be(DateTime.Parse(expected));
            DemoResetService.DelayUntilNextRun(at, Toronto).Should().BePositive().And.BeLessThanOrEqualTo(TimeSpan.FromHours(25));
        }
    }
}
