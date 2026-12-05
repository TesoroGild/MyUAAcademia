using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;
using Moq;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Services;
using units.Helper;

namespace units.Services
{
    public class UserCourseServiceTests
    {
        private const string Code = "STU-1";
        private static readonly RegistrationActor AsStudent = new(Code, IsStaff: false);
        private static readonly RegistrationActor AsStaff = new("STAFF-1", IsStaff: true);

        // Midi à Toronto (UTC-5 en hiver, UTC-4 après le 14 mars 2027)
        private static readonly DateTimeOffset Dec1 = new(2026, 12, 1, 17, 0, 0, TimeSpan.Zero);      // Hiver 2027 ouvert, Automne 2026 verrouillé, Été 2027 pas ouvert
        private static readonly DateTimeOffset Mar20 = new(2027, 3, 20, 16, 0, 0, TimeSpan.Zero);     // Hiver 2027 verrouillé
        private static readonly DateTimeOffset May1 = new(2027, 5, 1, 16, 0, 0, TimeSpan.Zero);       // Hiver 2027 terminé

        private static readonly List<ClassesCourses> Catalog =
        [
            Cc(10, "INF101", "Hiver", "2027", "Lundi", "09:00", "12:00", 300),
            Cc(11, "MAT100", "Hiver", "2027", "Mardi", "09:00", "12:00", 250),
            Cc(12, "PHY101", "Hiver", "2027", "Mercredi", "09:00", "12:00", 100),
            Cc(13, "CHM101", "Hiver", "2027", "Jeudi", "09:00", "12:00", 100),
            Cc(14, "BIO101", "Hiver", "2027", "Vendredi", "09:00", "12:00", 100),
            Cc(15, "ART101", "Hiver", "2027", "Lundi", "13:00", "16:00", 100),
            Cc(16, "MAT200", "Hiver", "2027", "Lundi", "10:30", "12:00", 200),   // chevauche INF101
            Cc(17, "MAT210", "Hiver", "2027", "Lundi", "12:00", "13:00", 200),   // commence quand INF101 finit
            Cc(18, "ECO100", "Hiver", "2027", "Mardi", "13:00", "16:00", 150, program: "Q"),
            Cc(20, "PHY200", "Automne", "2026", "Lundi", "09:00", "12:00", 400), // même créneau qu'INF101, autre session
            Cc(30, "BIO300", "Printemps", "2027", "Lundi", "09:00", "12:00", 100),
            Cc(40, "CHM400", "Été", "2027", "Lundi", "09:00", "12:00", 200),
        ];

        private readonly Mock<IUserCourseInterface> _userCourses = new();
        private readonly Mock<IClasseCourseInterface> _classeCourses = new();
        private readonly Mock<IBillInterface> _bills = new();
        private readonly Mock<IBulletinInterface> _bulletins = new();
        private readonly Mock<IUserInterface> _users = new();
        private readonly Mock<IUserProgramInterface> _userPrograms = new();
        private List<UserCourse>? _added;

        private static ClassesCourses Cc(int id, string sigle, string session, string year,
            string day, string start, string end, double price, string program = "P") =>
            new()
            {
                Id = id,
                CourseSigle = sigle,
                SessionCourse = session,
                YearCourse = year,
                Jours = day,
                StartTime = start,
                EndTime = end,
                Course = new Courses { Sigle = sigle, Price = price, ProgramTitle = program }
            };

        public UserCourseServiceTests()
        {
            _classeCourses.Setup(x => x.GetClassesCourses(It.IsAny<IEnumerable<int>>()))
                .Returns((IEnumerable<int> ids) => Catalog.Where(c => ids.Contains(c.Id)).ToList());
            _users.Setup(x => x.StudentExists(It.IsAny<string>())).Returns(true);
            _userCourses.Setup(x => x.GetStudentClasseCourse(Code)).Returns(new List<int>());
            _userCourses.Setup(x => x.RegisterStudentsToCoursesAsync(It.IsAny<List<UserCourse>>()))
                .Callback<List<UserCourse>>(l => _added = l)
                .ReturnsAsync((List<UserCourse> l) => l.Count);
            _userCourses.Setup(x => x.DropCourses(It.IsAny<List<UserCourse>>())).ReturnsAsync((List<UserCourse> l) => l.Count);
            _bulletins.Setup(x => x.CreateBulletin(It.IsAny<Bulletins>())).Returns(1);
            _bulletins.Setup(x => x.RemoveCourseTranscript(It.IsAny<Bulletins>())).ReturnsAsync(1);
            _bills.Setup(x => x.CreateBill(It.IsAny<Bills>())).Returns((Bills b) => b);
            _bills.Setup(x => x.UpdateBill(It.IsAny<Bills>())).Returns(1);
            GivenPrograms(new ProgEnrFinDto { Title = "P", Status = ApplicationStatus.Enrolled, HasFinished = false });
        }

        private UserCourseService Sut(DateTimeOffset? utcNow = null)
        {
            // La base en mémoire ne gère pas les transactions : on l'autorise à les ignorer
            var context = new DataContext(new DbContextOptionsBuilder<DataContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options);
            var calendar = new SessionCalendar(Options.Create(SessionsOptions.Quebec()), new FixedTimeProvider(utcNow ?? Dec1));
            return new UserCourseService(context, _userCourses.Object, _classeCourses.Object,
                _bills.Object, _bulletins.Object, _users.Object, _userPrograms.Object, calendar);
        }

        private static UsersCoursesList Request(List<int>? add = null, List<int>? drop = null) =>
            new() { PermanentCodes = [Code], ProgramTitle = "P", CCourseIdsToAdd = add, CCourseIdsToDrop = drop };

        private void GivenRegistered(params int[] ids) =>
            _userCourses.Setup(x => x.GetStudentClasseCourse(Code)).Returns(ids.ToList());

        private void GivenPrograms(params ProgEnrFinDto[] programs) =>
            _userPrograms.Setup(x => x.GetStudentPrograms(Code)).Returns(programs.ToList());

        private void VerifyNothingWritten()
        {
            _userCourses.Verify(x => x.RegisterStudentsToCoursesAsync(It.IsAny<List<UserCourse>>()), Times.Never);
            _userCourses.Verify(x => x.DropCourses(It.IsAny<List<UserCourse>>()), Times.Never);
            _bulletins.Verify(x => x.CreateBulletin(It.IsAny<Bulletins>()), Times.Never);
            _bills.Verify(x => x.CreateBill(It.IsAny<Bills>()), Times.Never);
            _bills.Verify(x => x.UpdateBill(It.IsAny<Bills>()), Times.Never);
            _bills.Verify(x => x.DeleteBill(It.IsAny<Bills>()), Times.Never);
        }

        // ── Étape 2 : session du cours, fenêtre, facture, tout ou rien ────────

        // Régression : la session était déduite de la date du jour (Automne 2026 en décembre),
        // alors que l'étudiant s'inscrit à l'Hiver 2027 : la facture ne trouvait aucun cours (409)
        [Fact]
        public async Task Add_NextWinterCourses_InDecember_RegistersAndCreatesTheWinterBill()
        {
            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [10, 11]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            _added.Should().HaveCount(2);
            _bulletins.Verify(x => x.CreateBulletin(It.IsAny<Bulletins>()), Times.Exactly(2));
            _bills.Verify(x => x.CreateBill(It.Is<Bills>(b =>
                b.SessionStudy == "Hiver" && b.YearStudy == "2027" && b.Amount == 550
                && b.DateOfIssue.Kind == DateTimeKind.Utc)), Times.Once);
        }

        // Régression : une facture existait déjà pour la session, la deuxième inscription était refusée (409)
        [Fact]
        public async Task Add_WhenTheSessionBillExists_RecalculatesIt_InsteadOfRefusing()
        {
            GivenRegistered(10);
            var bill = new Bills { SessionStudy = "Hiver", YearStudy = "2027", PermanentCode = Code, Amount = 300 };
            _bills.Setup(x => x.FindBill("Hiver", "2027", Code)).Returns(bill);

            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [11]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            bill.Amount.Should().Be(550);
            _bills.Verify(x => x.UpdateBill(bill), Times.Once);
            _bills.Verify(x => x.CreateBill(It.IsAny<Bills>()), Times.Never);
        }

        [Fact]
        public async Task Drop_InRegistration_RemovesTheCourseAndLowersTheBill()
        {
            GivenRegistered(10, 11);
            var bill = new Bills { SessionStudy = "Hiver", YearStudy = "2027", PermanentCode = Code, Amount = 550 };
            _bills.Setup(x => x.FindBill("Hiver", "2027", Code)).Returns(bill);
            _bulletins.Setup(x => x.CourseExists(Code, "MAT100")).Returns(true);

            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(drop: [11]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            _userCourses.Verify(x => x.DropCourses(It.Is<List<UserCourse>>(l => l.Single().CCourseId == 11)), Times.Once);
            _bulletins.Verify(x => x.RemoveCourseTranscript(It.Is<Bulletins>(b => b.Sigle == "MAT100")), Times.Once);
            bill.Amount.Should().Be(300);
        }

        [Fact]
        public async Task Drop_TheLastCourseOfTheSession_DeletesTheBill()
        {
            GivenRegistered(10);
            var bill = new Bills { SessionStudy = "Hiver", YearStudy = "2027", PermanentCode = Code, Amount = 300 };
            _bills.Setup(x => x.FindBill("Hiver", "2027", Code)).Returns(bill);

            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(drop: [10]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            _bills.Verify(x => x.DeleteBill(bill), Times.Once);
        }

        [Fact]
        public async Task Student_AddInALockedSession_Returns409RegistrationClosed_AndWritesNothing()
        {
            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [20]));

            result.Outcome.Should().Be(ReviewOutcome.Conflict);
            result.Code.Should().Be("REGISTRATION_CLOSED");
            result.Message.Should().Contain("Automne 2026");
            VerifyNothingWritten();
        }

        // Tout ou rien : un seul cours hors période annule toute la demande
        [Fact]
        public async Task OneClosedCourseInTheRequest_WritesNothingAtAll()
        {
            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [10, 20]));

            result.Code.Should().Be("REGISTRATION_CLOSED");
            VerifyNothingWritten();
        }

        [Fact]
        public async Task Student_AddBeforeRegistrationOpens_Returns409RegistrationClosed()
        {
            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [40]));

            result.Code.Should().Be("REGISTRATION_CLOSED");
            result.Message.Should().Contain("ouvriront");
            VerifyNothingWritten();
        }

        // Le lendemain de la fin des modifications, à l'heure de Toronto
        [Theory]
        [InlineData(4, ReviewOutcome.Ok)]          // 19 janvier 23 h à Toronto : encore ouvert
        [InlineData(6, ReviewOutcome.Conflict)]    // 20 janvier 1 h à Toronto : fermé
        public async Task Student_AddAroundTheModificationDeadline(int utcHourOnJan20, ReviewOutcome expected)
        {
            var result = await Sut(new DateTimeOffset(2027, 1, 20, utcHourOnJan20, 0, 0, TimeSpan.Zero))
                .UpdateRegistrationsAsync(AsStudent, Request(add: [10]));

            result.Outcome.Should().Be(expected);
        }

        [Fact]
        public async Task CourseInAnUnknownSession_Returns400UnknownSession()
        {
            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [30]));

            result.Outcome.Should().Be(ReviewOutcome.BadRequest);
            result.Code.Should().Be("UNKNOWN_SESSION");
            VerifyNothingWritten();
        }

        [Fact]
        public async Task UnknownCourseId_Returns404()
        {
            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [999]));

            result.Outcome.Should().Be(ReviewOutcome.NotFound);
            VerifyNothingWritten();
        }

        [Fact]
        public async Task AddingACourseAlreadyTaken_OrDroppingOneNotTaken_ChangesNothing()
        {
            GivenRegistered(10);

            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [10], drop: [11]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            VerifyNothingWritten();
        }

        // Régression : les listes nullables étaient lues avec .Count (500 si le client en omettait une)
        [Fact]
        public async Task MissingAddList_StillDrops()
        {
            GivenRegistered(10, 11);

            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: null, drop: [11]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
        }

        [Fact]
        public async Task NoCourseAtAll_Returns400()
        {
            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request());

            result.Outcome.Should().Be(ReviewOutcome.BadRequest);
            VerifyNothingWritten();
        }

        // ── Étape 3 : traçage et personnel hors délai ─────────────────────────

        [Fact]
        public async Task Student_SelfRegistration_IsTimestamped_ButNotAttributedToStaff()
        {
            await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [10]));

            var uc = _added!.Single();
            uc.EnrolledByCode.Should().BeNull();
            uc.IsLateRegistration.Should().BeFalse();
            uc.EnrolledAt!.Value.Kind.Should().Be(DateTimeKind.Utc);
        }

        [Fact]
        public async Task Staff_InRegistration_IsTraced_ButNotLate()
        {
            var result = await Sut().UpdateRegistrationsAsync(AsStaff, Request(add: [10]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            _added!.Single().EnrolledByCode.Should().Be("STAFF-1");
            _added!.Single().IsLateRegistration.Should().BeFalse();
        }

        [Fact]
        public async Task Staff_InALockedSession_RegistersLate()
        {
            var result = await Sut(Mar20).UpdateRegistrationsAsync(AsStaff, Request(add: [10]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            _added!.Single().IsLateRegistration.Should().BeTrue();
            _added!.Single().EnrolledByCode.Should().Be("STAFF-1");
        }

        [Fact]
        public async Task Staff_BeforeRegistrationOpens_RegistersLate()
        {
            var result = await Sut().UpdateRegistrationsAsync(AsStaff, Request(add: [40]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            _added!.Single().IsLateRegistration.Should().BeTrue();
        }

        [Fact]
        public async Task Staff_InAFinishedSession_Returns409SessionFinished()
        {
            var result = await Sut(May1).UpdateRegistrationsAsync(AsStaff, Request(add: [10]));

            result.Code.Should().Be("SESSION_FINISHED");
            VerifyNothingWritten();
        }

        // L'exception du personnel vaut pour les ajouts : un retrait hors période relève de l'abandon (à venir)
        [Fact]
        public async Task Staff_DropOutsideRegistration_IsStillRefused()
        {
            GivenRegistered(10);

            var result = await Sut(Mar20).UpdateRegistrationsAsync(AsStaff, Request(drop: [10]));

            result.Code.Should().Be("REGISTRATION_CLOSED");
            VerifyNothingWritten();
        }

        [Fact]
        public async Task Student_InALockedSession_IsAlwaysRefused()
        {
            var result = await Sut(Mar20).UpdateRegistrationsAsync(AsStudent, Request(add: [10]));

            result.Code.Should().Be("REGISTRATION_CLOSED");
            VerifyNothingWritten();
        }

        // ── Étape 3 : conflits d'horaire ──────────────────────────────────────

        [Fact]
        public async Task Add_OverlappingACourseAlreadyTaken_Returns409ScheduleConflict()
        {
            GivenRegistered(10);

            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [16]));

            result.Code.Should().Be("SCHEDULE_CONFLICT");
            result.Message.Should().Contain("INF101");
            VerifyNothingWritten();
        }

        [Fact]
        public async Task Add_TwoOverlappingCoursesInTheSameRequest_Returns409ScheduleConflict()
        {
            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [10, 16]));

            result.Code.Should().Be("SCHEDULE_CONFLICT");
            VerifyNothingWritten();
        }

        [Fact]
        public async Task ScheduleConflict_AppliesToStaffToo()
        {
            GivenRegistered(10);

            var result = await Sut().UpdateRegistrationsAsync(AsStaff, Request(add: [16]));

            result.Code.Should().Be("SCHEDULE_CONFLICT");
        }

        [Theory]
        [InlineData(10, 17)]   // 09:00–12:00 puis 12:00–13:00 : bout à bout, pas de chevauchement
        [InlineData(10, 11)]   // même heure, autre jour
        [InlineData(20, 10)]   // même créneau, autre session
        public async Task Add_WithoutRealOverlap_IsAccepted(int alreadyTaken, int added)
        {
            GivenRegistered(alreadyTaken);

            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [added]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
        }

        // ── Étape 3 : maximum par session et programme du cours ───────────────

        [Fact]
        public async Task Add_ASixthCourseInTheSession_Returns409MaxCoursesReached()
        {
            GivenRegistered(10, 11, 12, 13, 14);

            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [15]));

            result.Code.Should().Be("MAX_COURSES_REACHED");
            VerifyNothingWritten();
        }

        [Fact]
        public async Task MaxCourses_IsCountedPerSession()
        {
            GivenRegistered(20, 10, 11, 12, 13);   // 1 cours d'Automne 2026 + 4 d'Hiver 2027

            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [14]));   // 5e cours d'Hiver 2027

            result.Outcome.Should().Be(ReviewOutcome.Ok);
        }

        [Fact]
        public async Task Add_ACourseOfAnotherProgram_Returns409NotInProgram()
        {
            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [18]));

            result.Code.Should().Be("NOT_IN_PROGRAM");
            result.Message.Should().Contain("ECO100");
            VerifyNothingWritten();
        }

        [Fact]
        public async Task Add_WhenAdmittedButNotEnrolledInTheProgram_Returns409NotInProgram()
        {
            GivenPrograms(new ProgEnrFinDto { Title = "P", Status = ApplicationStatus.Accepted, HasFinished = false });

            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(add: [10]));

            result.Code.Should().Be("NOT_IN_PROGRAM");
        }

        [Fact]
        public async Task Drop_IsNotSubjectToTheProgramRule()
        {
            GivenRegistered(10);
            GivenPrograms();

            var result = await Sut().UpdateRegistrationsAsync(AsStudent, Request(drop: [10]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
        }
    }
}