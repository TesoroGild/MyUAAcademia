using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Services;
using units.Helper;

namespace units.Services
{
    public class ClasseCourseServiceTests
    {
        private const string Code = "STU-1";
        private static readonly RegistrationActor AsStudent = new(Code, IsStaff: false);
        private static readonly RegistrationActor AsStaff = new("STAFF-1", IsStaff: true);

        // 1er décembre 2026, midi à Toronto : Hiver 2027 ouvert, Automne 2026 verrouillé,
        // Été 2027 pas encore ouvert, Hiver 2026 terminé
        private static readonly DateTimeOffset Dec1 = new(2026, 12, 1, 17, 0, 0, TimeSpan.Zero);

        private readonly Mock<IClasseCourseInterface> _classeCourses = new();
        private readonly Mock<IUserProgramInterface> _userPrograms = new();

        public ClasseCourseServiceTests()
        {
            _userPrograms.Setup(x => x.GetStudentPrograms(Code)).Returns(new List<ProgEnrFinDto>
            {
                new() { Title = "P", Status = ApplicationStatus.Enrolled, HasFinished = false }
            });
            _classeCourses.Setup(x => x.GetAvailableClassesCourses(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IEnumerable<string>>()))
                .Returns(new List<ClasseCoursesName> { new() { Id = 21, Sigle = "INF1070" } });
        }

        private ClasseCourseService Sut() =>
            new(_classeCourses.Object, _userPrograms.Object,
                new SessionCalendar(Options.Create(SessionsOptions.Quebec()), new FixedTimeProvider(Dec1)));

        private static SessionKeyDto S(string session, string year) => new() { SessionCourse = session, YearCourse = year };

        private void VerifyNothingListed() =>
            _classeCourses.Verify(x => x.GetAvailableClassesCourses(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IEnumerable<string>>()), Times.Never);

        [Fact]
        public void Student_OpenSession_GetsTheCoursesOfThatYearAndOfTheirPrograms()
        {
            var result = Sut().GetAvailableCourses(AsStudent, Code, S("Hiver", "2027"));

            result.Result.Outcome.Should().Be(ReviewOutcome.Ok);
            result.Courses.Should().ContainSingle();
            _classeCourses.Verify(x => x.GetAvailableClassesCourses("Hiver", "2027",
                It.Is<IEnumerable<string>>(t => t.SequenceEqual(new[] { "P" }))), Times.Once);
        }

        [Fact]
        public void Student_LockedSession_Returns409RegistrationClosed_AndListsNothing()
        {
            var result = Sut().GetAvailableCourses(AsStudent, Code, S("Automne", "2026"));

            result.Result.Code.Should().Be("REGISTRATION_CLOSED");
            result.Courses.Should().BeEmpty();
            VerifyNothingListed();
        }

        [Fact]
        public void Student_SessionNotOpenYet_Returns409RegistrationClosed()
        {
            var result = Sut().GetAvailableCourses(AsStudent, Code, S("Été", "2027"));

            result.Result.Code.Should().Be("REGISTRATION_CLOSED");
            result.Result.Message.Should().Contain("ouvriront");
            VerifyNothingListed();
        }

        // Le personnel peut inscrire hors délai : il doit donc voir les cours
        [Fact]
        public void Staff_LockedSession_GetsTheCourses()
        {
            var result = Sut().GetAvailableCourses(AsStaff, Code, S("Automne", "2026"));

            result.Result.Outcome.Should().Be(ReviewOutcome.Ok);
        }

        [Fact]
        public void Staff_FinishedSession_Returns409SessionFinished()
        {
            var result = Sut().GetAvailableCourses(AsStaff, Code, S("Hiver", "2026"));

            result.Result.Code.Should().Be("SESSION_FINISHED");
            VerifyNothingListed();
        }

        [Theory]
        [InlineData("Printemps", "2027")]
        [InlineData("Hiver", "abc")]
        public void UnknownSessionOrYear_Returns400UnknownSession(string session, string year)
        {
            var result = Sut().GetAvailableCourses(AsStudent, Code, S(session, year));

            result.Result.Outcome.Should().Be(ReviewOutcome.BadRequest);
            result.Result.Code.Should().Be("UNKNOWN_SESSION");
            VerifyNothingListed();
        }

        [Fact]
        public void OnlyEnrolledAndUnfinishedPrograms_AreUsed()
        {
            _userPrograms.Setup(x => x.GetStudentPrograms(Code)).Returns(new List<ProgEnrFinDto>
            {
                new() { Title = "P", Status = ApplicationStatus.Enrolled, HasFinished = false },
                new() { Title = "Q", Status = ApplicationStatus.Accepted, HasFinished = false },
                new() { Title = "R", Status = ApplicationStatus.Enrolled, HasFinished = true }
            });

            Sut().GetAvailableCourses(AsStudent, Code, S("Hiver", "2027"));

            _classeCourses.Verify(x => x.GetAvailableClassesCourses("Hiver", "2027",
                It.Is<IEnumerable<string>>(t => t.SequenceEqual(new[] { "P" }))), Times.Once);
        }

        [Fact]
        public void SessionNameAndYear_AreNormalized()
        {
            Sut().GetAvailableCourses(AsStudent, Code, S("hiver", " 2027 "));

            _classeCourses.Verify(x => x.GetAvailableClassesCourses("Hiver", "2027", It.IsAny<IEnumerable<string>>()), Times.Once);
        }
    }
}