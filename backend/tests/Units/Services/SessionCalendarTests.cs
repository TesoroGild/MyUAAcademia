using FluentAssertions;
using Microsoft.Extensions.Options;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Services;
using System.Globalization;
using units.Helper;

namespace units.Services
{
    public class SessionCalendarTests
    {
        private static SessionCalendar Sut(DateTimeOffset? utcNow = null) =>
            new(Options.Create(SessionsOptions.Quebec()), new FixedTimeProvider(utcNow ?? DateTimeOffset.UtcNow));

        private static DateOnly D(string iso) => DateOnly.Parse(iso, CultureInfo.InvariantCulture);

        [Fact]
        public void Winter2027_HasTheThreeDeadlinesOfTheSpec()
        {
            var c = Sut().Find("Hiver", 2027)!;

            c.Start.Should().Be(D("2027-01-05"));
            c.End.Should().Be(D("2027-04-27"));
            c.OpensAt.Should().Be(D("2026-09-05"));
            c.ModificationDeadline.Should().Be(D("2027-01-19"));
            c.WithdrawalDeadline.Should().Be(D("2027-03-13"));
        }

        // Toutes les dates limites sont incluses : la phase change le lendemain
        [Theory]
        [InlineData("2026-09-04", SessionPhase.NotOpen)]
        [InlineData("2026-09-05", SessionPhase.Registration)]
        [InlineData("2027-01-19", SessionPhase.Registration)]
        [InlineData("2027-01-20", SessionPhase.Withdrawal)]
        [InlineData("2027-03-13", SessionPhase.Withdrawal)]
        [InlineData("2027-03-14", SessionPhase.Locked)]
        [InlineData("2027-04-27", SessionPhase.Locked)]
        [InlineData("2027-04-28", SessionPhase.Finished)]
        public void Winter2027_PhaseAtEachBound(string day, SessionPhase expected)
        {
            var sut = Sut();
            sut.GetPhase(sut.Find("Hiver", 2027)!, D(day)).Should().Be(expected);
        }

        // Passage d'année : en décembre, l'Hiver de l'année suivante est déjà ouvert
        [Fact]
        public void OnDecember1st2026_NextWinterIsOpen_AutumnIsLocked_LastWinterIsFinished()
        {
            var sut = Sut();
            var day = D("2026-12-01");

            sut.GetPhase(sut.Find("Hiver", 2027)!, day).Should().Be(SessionPhase.Registration);
            sut.GetPhase(sut.Find("Automne", 2026)!, day).Should().Be(SessionPhase.Locked);
            sut.GetPhase(sut.Find("Hiver", 2026)!, day).Should().Be(SessionPhase.Finished);
        }

        [Fact]
        public void Today_UsesTorontoTime_NotUtc()
        {
            // 19 janvier 2027 à 23 h à Toronto = 20 janvier à 4 h UTC
            var sut = Sut(new DateTimeOffset(2027, 1, 20, 4, 0, 0, TimeSpan.Zero));

            sut.Today().Should().Be(D("2027-01-19"));
            sut.GetPhaseToday(sut.Find("Hiver", 2027)!).Should().Be(SessionPhase.Registration);
        }

        [Fact]
        public void Today_JustAfterMidnightInToronto_MovesToTheNextPhase()
        {
            // 20 janvier 2027 à 0 h 30 à Toronto
            var sut = Sut(new DateTimeOffset(2027, 1, 20, 5, 30, 0, TimeSpan.Zero));

            sut.GetPhaseToday(sut.Find("Hiver", 2027)!).Should().Be(SessionPhase.Withdrawal);
        }

        [Theory]
        [InlineData("Printemps")]
        [InlineData("")]
        public void Find_UnknownSession_ReturnsNull(string name) =>
            Sut().Find(name, 2027).Should().BeNull();

        [Fact]
        public void Find_IsCaseInsensitive_AndReturnsTheCanonicalName() =>
            Sut().Find("été", 2027)!.Session.Should().Be("Été");

        [Theory]
        [InlineData("2027", true)]
        [InlineData(" 2027 ", true)]
        [InlineData("abc", false)]
        [InlineData("", false)]
        [InlineData("0", false)]
        public void Find_WithYearAsText(string year, bool found) =>
            (Sut().Find("Hiver", year) is not null).Should().Be(found);

        [Fact]
        public void EmptyConfiguration_FallsBackToQuebecSessions()
        {
            var sut = new SessionCalendar(Options.Create(new SessionsOptions()), new FixedTimeProvider(DateTimeOffset.UtcNow));

            sut.Find("Automne", 2026)!.Start.Should().Be(D("2026-09-02"));
        }

        [Fact]
        public void Label_IsSessionAndYear() =>
            Sut().Find("Hiver", 2027)!.Label.Should().Be("Hiver 2027");
    }
}