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
        private readonly Mock<ICourseInterface> _courses = new();

        public ClasseCourseServiceTests()
        {
            _userPrograms.Setup(x => x.GetStudentPrograms(Code)).Returns(new List<ProgEnrFinDto>
            {
                new() { Title = "P", Status = ApplicationStatus.Enrolled, HasFinished = false }
            });
            _classeCourses.Setup(x => x.GetAvailableClassesCourses(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IEnumerable<string>>()))
                .Returns(new List<ClasseCoursesName> { new() { Id = 21, Sigle = "INF1070" } });
            _classeCourses.Setup(x => x.GetSessionClassesCourses(It.IsAny<string>(), It.IsAny<string>())).Returns(new List<ClassesCourses>());
            _classeCourses.Setup(x => x.AddClassesCourses(It.IsAny<IEnumerable<ClassesCourses>>()))
                .Callback<IEnumerable<ClassesCourses>>(l => _copied = l.ToList())
                .Returns((IEnumerable<ClassesCourses> l) => l.Count());
        }

        private ClasseCourseService Sut() =>
            new(_classeCourses.Object, _userPrograms.Object,
                new SessionCalendar(Options.Create(SessionsOptions.Quebec()), new FixedTimeProvider(Dec1)),
                _courses.Object);

        private static SessionKeyDto S(string session, string year) => new() { SessionCourse = session, YearCourse = year };

        private void VerifyNothingListed() =>
            _classeCourses.Verify(x => x.GetAvailableClassesCourses(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IEnumerable<string>>()), Times.Never);

        private List<ClassesCourses>? _copied;

        private static ClassesCourses Sec(string sigle, string room, string day, string start, string end,
            string session, string year, string? prof = null) => new()
            {
                CourseSigle = sigle,
                ClasseName = room,
                Jours = day,
                StartTime = start,
                EndTime = end,
                SessionCourse = session,
                YearCourse = year,
                EmployeeCode = "emp1",
                TaughtBy = prof
            };

        // Hiver 2026 : trois séances, dont deux avec professeur
        private void GivenWinter2026() =>
            _classeCourses.Setup(x => x.GetSessionClassesCourses("Hiver", "2026")).Returns(new List<ClassesCourses>
            {
        Sec("INF1070", "CS-2050", "Lundi", "09:30", "12:30", "Hiver", "2026", "PROF-1"),
        Sec("INF2050", "CS-2050", "Lundi", "13:30", "16:30", "Hiver", "2026"),
        Sec("INF3105", "CS-3000", "Mardi", "18:00", "21:00", "Hiver", "2026", "PROF-2"),
            });

        private void GivenWinter2027(params ClassesCourses[] sections) =>
            _classeCourses.Setup(x => x.GetSessionClassesCourses("Hiver", "2027")).Returns(sections.ToList());

        private static CopySessionDto Copy(string fromS, string fromY, string toS, string toY, bool keepProfessors = true) =>
            new() { FromSession = fromS, FromYear = fromY, ToSession = toS, ToYear = toY, KeepProfessors = keepProfessors };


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

        [Fact]
        public void CopySession_CopiesEverySection_IntoTheTargetSession()
        {
            GivenWinter2026();

            var r = Sut().CopySession(AsStaff, Copy("Hiver", "2026", "Hiver", "2027"));

            r.Result.Outcome.Should().Be(ReviewOutcome.Ok);
            r.Copied.Should().Be(3);
            _copied.Should().OnlyContain(c => c.SessionCourse == "Hiver" && c.YearCourse == "2027" && c.EmployeeCode == "STAFF-1");
            _copied!.Single(c => c.CourseSigle == "INF1070").TaughtBy.Should().Be("PROF-1");
        }

        [Fact]
        public void CopySession_WithoutProfessors_LeavesTaughtByEmpty()
        {
            GivenWinter2026();

            Sut().CopySession(AsStaff, Copy("Hiver", "2026", "Hiver", "2027", keepProfessors: false));

            _copied.Should().OnlyContain(c => c.TaughtBy == null);
        }

        [Fact]
        public void CopySession_RoomAlreadyTaken_SkipsTheSection_AndListsIt()
        {
            GivenWinter2026();
            GivenWinter2027(Sec("MAT100", "CS-2050", "Lundi", "10:00", "11:00", "Hiver", "2027"));   // chevauche INF1070

            var r = Sut().CopySession(AsStaff, Copy("Hiver", "2026", "Hiver", "2027"));

            r.Copied.Should().Be(2);
            r.Skipped.Should().ContainSingle().Which.Should().Contain("INF1070");
        }

        [Fact]
        public void CopySession_ProfessorBusy_CopiesTheSectionWithoutProfessor()
        {
            GivenWinter2026();
            GivenWinter2027(Sec("MAT100", "CS-9999", "Lundi", "09:00", "10:00", "Hiver", "2027", "PROF-1"));   // PROF-1 déjà pris

            var r = Sut().CopySession(AsStaff, Copy("Hiver", "2026", "Hiver", "2027"));

            r.Copied.Should().Be(3);
            r.WithoutProfessor.Should().Be(1);
            _copied!.Single(c => c.CourseSigle == "INF1070").TaughtBy.Should().BeNull();
        }

        // Relancer la copie ne duplique rien
        [Fact]
        public void CopySession_RunTwice_CopiesNothingTheSecondTime()
        {
            GivenWinter2026();
            GivenWinter2027(
                Sec("INF1070", "CS-2050", "Lundi", "09:30", "12:30", "Hiver", "2027", "PROF-1"),
                Sec("INF2050", "CS-2050", "Lundi", "13:30", "16:30", "Hiver", "2027"),
                Sec("INF3105", "CS-3000", "Mardi", "18:00", "21:00", "Hiver", "2027", "PROF-2"));

            var r = Sut().CopySession(AsStaff, Copy("Hiver", "2026", "Hiver", "2027"));

            r.Copied.Should().Be(0);
            r.Skipped.Should().HaveCount(3);
            _classeCourses.Verify(x => x.AddClassesCourses(It.IsAny<IEnumerable<ClassesCourses>>()), Times.Never);
        }

        [Theory]
        [InlineData("Hiver", "2026", "Automne", "2026", "TARGET_SESSION_CLOSED")]   // déjà verrouillée le 1er décembre
        [InlineData("Hiver", "2026", "Hiver", "2028", "TARGET_SESSION_TOO_FAR")]    // plus loin que l'année prochaine
        [InlineData("Hiver", "2027", "Hiver", "2027", "SAME_SESSION")]
        [InlineData("Printemps", "2026", "Hiver", "2027", "UNKNOWN_SESSION")]
        [InlineData("Été", "2026", "Hiver", "2027", "NOTHING_TO_COPY")]             // aucune séance en Été 2026
        public void CopySession_Refusals(string fromS, string fromY, string toS, string toY, string expectedCode)
        {
            GivenWinter2026();

            var r = Sut().CopySession(AsStaff, Copy(fromS, fromY, toS, toY));

            r.Result.Code.Should().Be(expectedCode);
            _classeCourses.Verify(x => x.AddClassesCourses(It.IsAny<IEnumerable<ClassesCourses>>()), Times.Never);
        }
    

        private static ProgramSessionDto Ps(string session, string year) =>
            new() { ProgramTitle = "P", SessionCourse = session, YearCourse = year };

        // Régression : sans l'année, Hiver 2026 et Hiver 2027 étaient mélangés sur la page du personnel
        [Fact]
        public void ProgramSession_PassesTheProgramSiglesAndTheCanonicalSessionYear()
        {
            _courses.Setup(x => x.GetProgramCourses("P")).Returns(new List<Courses> { new() { Sigle = "INF1070" }, new() { Sigle = "INF2050" } });
            _classeCourses.Setup(x => x.GetClasseCourseByProgramSession(It.IsAny<ICollection<string>>(), "Hiver", "2027"))
                .Returns(new List<ClassesCourses> { Sec("INF1070", "CS-2050", "Lundi", "09:30", "12:30", "Hiver", "2027") });

            var r = Sut().GetProgramSessionClassesCourses(Ps("hiver", " 2027 "));

            r.Result.Outcome.Should().Be(ReviewOutcome.Ok);
            r.Courses.Should().ContainSingle(c => c.CourseSigle == "INF1070");
            _classeCourses.Verify(x => x.GetClasseCourseByProgramSession(
                It.Is<ICollection<string>>(l => l.SequenceEqual(new[] { "INF1070", "INF2050" })), "Hiver", "2027"), Times.Once);
        }

        // Une session terminée reste consultable : c'est l'inscription qui refuse (SESSION_FINISHED)
        [Fact]
        public void ProgramSession_FinishedSession_IsStillListed()
        {
            _courses.Setup(x => x.GetProgramCourses("P")).Returns(new List<Courses>());
            _classeCourses.Setup(x => x.GetClasseCourseByProgramSession(It.IsAny<ICollection<string>>(), "Hiver", "2026"))
                .Returns(new List<ClassesCourses>());

            Sut().GetProgramSessionClassesCourses(Ps("Hiver", "2026")).Result.Outcome.Should().Be(ReviewOutcome.Ok);
        }

        [Theory]
        [InlineData("Printemps", "2027")]
        [InlineData("Hiver", "abcd")]
        [InlineData("Hiver", "")]
        public void ProgramSession_UnknownSession_Returns400_AndListsNothing(string session, string year)
        {
            var r = Sut().GetProgramSessionClassesCourses(Ps(session, year));

            r.Result.Outcome.Should().Be(ReviewOutcome.BadRequest);
            r.Result.Code.Should().Be("UNKNOWN_SESSION");
            r.Courses.Should().BeEmpty();
            _classeCourses.Verify(x => x.GetClasseCourseByProgramSession(It.IsAny<ICollection<string>>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }
    }
}
