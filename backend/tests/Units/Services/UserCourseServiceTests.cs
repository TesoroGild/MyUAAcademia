using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;
using Moq;
using MyUAAcademiaB.Data;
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

        // 1er décembre 2026 à midi, heure de Toronto : Hiver 2027 en inscription,
        // Automne 2026 verrouillé, Été 2027 pas encore ouvert
        private static readonly DateTimeOffset Dec1 = new(2026, 12, 1, 17, 0, 0, TimeSpan.Zero);

        private static readonly List<ClassesCourses> Catalog =
        [
            Cc(10, "INF101", "Hiver", "2027", 300),
            Cc(11, "MAT100", "Hiver", "2027", 250),
            Cc(20, "PHY200", "Automne", "2026", 400),
            Cc(30, "BIO300", "Printemps", "2027", 100),
            Cc(40, "CHM400", "Été", "2027", 200),
        ];

        private readonly Mock<IUserCourseInterface> _userCourses = new();
        private readonly Mock<IClasseCourseInterface> _classeCourses = new();
        private readonly Mock<IBillInterface> _bills = new();
        private readonly Mock<IBulletinInterface> _bulletins = new();
        private readonly Mock<IUserInterface> _users = new();

        private static ClassesCourses Cc(int id, string sigle, string session, string year, double price) =>
            new() { Id = id, CourseSigle = sigle, SessionCourse = session, YearCourse = year, Course = new Courses { Sigle = sigle, Price = price } };

        public UserCourseServiceTests()
        {
            _classeCourses.Setup(x => x.GetClassesCourses(It.IsAny<IEnumerable<int>>()))
                .Returns((IEnumerable<int> ids) => Catalog.Where(c => ids.Contains(c.Id)).ToList());
            _users.Setup(x => x.StudentExists(It.IsAny<string>())).Returns(true);
            _userCourses.Setup(x => x.GetStudentClasseCourse(Code)).Returns(new List<int>());
            _userCourses.Setup(x => x.RegisterStudentsToCoursesAsync(It.IsAny<List<UserCourse>>())).ReturnsAsync((List<UserCourse> l) => l.Count);
            _userCourses.Setup(x => x.DropCourses(It.IsAny<List<UserCourse>>())).ReturnsAsync((List<UserCourse> l) => l.Count);
            _bulletins.Setup(x => x.CreateBulletin(It.IsAny<Bulletins>())).Returns(1);
            _bulletins.Setup(x => x.RemoveCourseTranscript(It.IsAny<Bulletins>())).ReturnsAsync(1);
            _bills.Setup(x => x.CreateBill(It.IsAny<Bills>())).Returns((Bills b) => b);
            _bills.Setup(x => x.UpdateBill(It.IsAny<Bills>())).Returns(1);
        }

        private UserCourseService Sut(DateTimeOffset? utcNow = null)
        {
            var context = new DataContext(new DbContextOptionsBuilder<DataContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options);
            var calendar = new SessionCalendar(Options.Create(SessionsOptions.Quebec()), new FixedTimeProvider(utcNow ?? Dec1));
            return new UserCourseService(context, _userCourses.Object, _classeCourses.Object,
                _bills.Object, _bulletins.Object, _users.Object, calendar);
        }

        private static UsersCoursesList Request(List<int>? add = null, List<int>? drop = null) =>
            new() { PermanentCodes = [Code], ProgramTitle = "P", CCourseIdsToAdd = add, CCourseIdsToDrop = drop };

        private void GivenRegistered(params int[] ids) =>
            _userCourses.Setup(x => x.GetStudentClasseCourse(Code)).Returns(ids.ToList());

        private void VerifyNothingWritten()
        {
            _userCourses.Verify(x => x.RegisterStudentsToCoursesAsync(It.IsAny<List<UserCourse>>()), Times.Never);
            _userCourses.Verify(x => x.DropCourses(It.IsAny<List<UserCourse>>()), Times.Never);
            _bulletins.Verify(x => x.CreateBulletin(It.IsAny<Bulletins>()), Times.Never);
            _bills.Verify(x => x.CreateBill(It.IsAny<Bills>()), Times.Never);
            _bills.Verify(x => x.UpdateBill(It.IsAny<Bills>()), Times.Never);
            _bills.Verify(x => x.DeleteBill(It.IsAny<Bills>()), Times.Never);
        }

        // Régression : la session était déduite de la date du jour (Automne 2026 en décembre),
        // alors que l'étudiant s'inscrit à l'Hiver 2027 : la facture ne trouvait aucun cours (409)
        [Fact]
        public async Task Add_NextWinterCourses_InDecember_RegistersAndCreatesTheWinterBill()
        {
            var result = await Sut().UpdateRegistrationsAsync(Request(add: [10, 11]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            _userCourses.Verify(x => x.RegisterStudentsToCoursesAsync(It.Is<List<UserCourse>>(l => l.Count == 2)), Times.Once);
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

            var result = await Sut().UpdateRegistrationsAsync(Request(add: [11]));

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

            var result = await Sut().UpdateRegistrationsAsync(Request(drop: [11]));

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

            var result = await Sut().UpdateRegistrationsAsync(Request(drop: [10]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            _bills.Verify(x => x.DeleteBill(bill), Times.Once);
        }

        [Fact]
        public async Task Add_InALockedSession_Returns409RegistrationClosed_AndWritesNothing()
        {
            var result = await Sut().UpdateRegistrationsAsync(Request(add: [20]));

            result.Outcome.Should().Be(ReviewOutcome.Conflict);
            result.Code.Should().Be("REGISTRATION_CLOSED");
            result.Message.Should().Contain("Automne 2026");
            VerifyNothingWritten();
        }

        // Tout ou rien : un seul cours hors période annule toute la demande
        [Fact]
        public async Task OneClosedCourseInTheRequest_WritesNothingAtAll()
        {
            var result = await Sut().UpdateRegistrationsAsync(Request(add: [10, 20]));

            result.Code.Should().Be("REGISTRATION_CLOSED");
            VerifyNothingWritten();
        }

        [Fact]
        public async Task Add_BeforeRegistrationOpens_Returns409RegistrationClosed()
        {
            var result = await Sut().UpdateRegistrationsAsync(Request(add: [40]));

            result.Code.Should().Be("REGISTRATION_CLOSED");
            result.Message.Should().Contain("ouvriront");
            VerifyNothingWritten();
        }

        // Le lendemain de la fin des modifications, à l'heure de Toronto
        [Theory]
        [InlineData(4, ReviewOutcome.Ok)]          // 19 janvier 23 h à Toronto : encore ouvert
        [InlineData(6, ReviewOutcome.Conflict)]    // 20 janvier 1 h à Toronto : fermé
        public async Task Add_AroundTheModificationDeadline(int utcHourOnJan20, ReviewOutcome expected)
        {
            var result = await Sut(new DateTimeOffset(2027, 1, 20, utcHourOnJan20, 0, 0, TimeSpan.Zero))
                .UpdateRegistrationsAsync(Request(add: [10]));

            result.Outcome.Should().Be(expected);
        }

        [Fact]
        public async Task CourseInAnUnknownSession_Returns400UnknownSession()
        {
            var result = await Sut().UpdateRegistrationsAsync(Request(add: [30]));

            result.Outcome.Should().Be(ReviewOutcome.BadRequest);
            result.Code.Should().Be("UNKNOWN_SESSION");
            VerifyNothingWritten();
        }

        [Fact]
        public async Task UnknownCourseId_Returns404()
        {
            var result = await Sut().UpdateRegistrationsAsync(Request(add: [999]));

            result.Outcome.Should().Be(ReviewOutcome.NotFound);
            VerifyNothingWritten();
        }

        [Fact]
        public async Task AddingACourseAlreadyTaken_OrDroppingOneNotTaken_ChangesNothing()
        {
            GivenRegistered(10);

            var result = await Sut().UpdateRegistrationsAsync(Request(add: [10], drop: [11]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            VerifyNothingWritten();
        }

        // Régression : les listes nullables étaient lues avec .Count (500 si le client en omettait une)
        [Fact]
        public async Task MissingAddList_StillDrops()
        {
            GivenRegistered(10, 11);

            var result = await Sut().UpdateRegistrationsAsync(Request(add: null, drop: [11]));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
        }

        [Fact]
        public async Task NoCourseAtAll_Returns400()
        {
            var result = await Sut().UpdateRegistrationsAsync(Request());

            result.Outcome.Should().Be(ReviewOutcome.BadRequest);
            VerifyNothingWritten();
        }
    }
}