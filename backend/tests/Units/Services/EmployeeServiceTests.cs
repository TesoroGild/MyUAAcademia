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
    public class EmployeeServiceTests
    {
        // GenerateCode n'utilise aucune dépendance
        private readonly EmployeeService _sut = new(new Mock<IEmployeeInterface>().Object, new Mock<IContractInterface>().Object,
            new Mock<ISessionCalendar>().Object);

        // ── Attributions de postes : chevauchement, double attribution, admin, fin anticipée ──

        private static readonly DateTimeOffset Dec3 = new(2026, 12, 3, 17, 0, 0, TimeSpan.Zero);

        private readonly Mock<IEmployeeInterface> _employees = new();
        private readonly Mock<IContractInterface> _contracts = new();
        private EmployeesContracts? _created;

        private static readonly Employees Prof = new() { Code = "EMP-2", FirstName = "Marie", LastName = "Dupont", UserRole = UserRole.Professor };
        private static readonly Contracts NewPost = new() { Code = "C-NEW", JobTitle = "Direction", Department = "Informatique", GrantedRole = UserRole.Director };

        public EmployeeServiceTests()
        {
            _employees.Setup(x => x.GetEmployee("EMP-2")).Returns(Prof);
            _contracts.Setup(x => x.GetContract("C-NEW")).Returns(NewPost);
            _employees.Setup(x => x.CreateUserContract(It.IsAny<EmployeesContracts>()))
                .Callback<EmployeesContracts>(a => _created = a).Returns((EmployeesContracts a) => a);
        }

        private EmployeeService Sut() => new(_employees.Object, _contracts.Object,
            new SessionCalendar(Options.Create(SessionsOptions.Quebec()), new FixedTimeProvider(Dec3)));

        private void GivenExisting(params EmployeesContracts[] assignments) =>
            _employees.Setup(x => x.GetAssignments("EMP-2")).Returns(assignments.ToList());

        private static EmployeesContracts Existing(string code, string start, string? end) => new()
        {
            EmpCode = "EMP-2", ContractCode = code, RealStartingDate = DateOnly.Parse(start),
            RealEndDate = end is null ? null : DateOnly.Parse(end), RealSalary = "1", AssignedByCode = "ADM-1"
        };

        private static AssignContractDto Dto(string start, string? end, string contract = "C-NEW") => new()
        {
            ContractCode = contract, RealStartingDate = DateOnly.Parse(start),
            RealEndDate = end is null ? null : DateOnly.Parse(end), RealSalary = "78000"
        };

        [Fact]
        public void Assign_NoOverlap_SavesWithCallerAndStatus()
        {
            GivenExisting(Existing("C-OLD", "2025-01-05", "2026-06-30"));

            var r = Sut().AssignContract("EMP-2", Dto("2027-01-05", "2027-12-20"), "ADM-1");

            r.Result.Outcome.Should().Be(ReviewOutcome.Ok);
            _created!.AssignedByCode.Should().Be("ADM-1");
            _created.AssignedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
            r.Assignment!.Status.Should().Be(AssignmentStatus.Upcoming);
            r.Assignment.GrantedRole.Should().Be(UserRole.Director);
        }

        // Une attribution peut commencer pendant la grâce de la précédente
        [Fact]
        public void Assign_StartsDuringGraceOfThePrevious_IsAccepted()
        {
            GivenExisting(Existing("C-OLD", "2025-01-05", "2026-11-20"));   // le 3 décembre : en grâce

            Sut().AssignContract("EMP-2", Dto("2026-11-21", null), "ADM-1").Result.Outcome.Should().Be(ReviewOutcome.Ok);
        }

        [Fact]
        public void Assign_Overlap_Returns409WithThePeriod()
        {
            GivenExisting(Existing("C-OLD", "2026-01-05", null));

            var r = Sut().AssignContract("EMP-2", Dto("2027-01-05", null), "ADM-1");

            r.Result.Outcome.Should().Be(ReviewOutcome.Conflict);
            r.Result.Code.Should().Be("CONTRACT_OVERLAP");
            r.Result.Message.Should().Contain("C-OLD").And.Contain("sans date de fin");
            _employees.Verify(x => x.CreateUserContract(It.IsAny<EmployeesContracts>()), Times.Never);
        }

        [Fact]
        public void Assign_SamePostTwice_Returns409AlreadyAssigned()
        {
            GivenExisting(Existing("C-NEW", "2020-01-05", "2020-06-30"));

            var r = Sut().AssignContract("EMP-2", Dto("2027-01-05", null), "ADM-1");

            r.Result.Code.Should().Be("CONTRACT_ALREADY_ASSIGNED");
        }

        [Fact]
        public void Assign_ToAdmin_Returns403()
        {
            _employees.Setup(x => x.GetEmployee("ADM-1")).Returns(new Employees { Code = "ADM-1", UserRole = UserRole.Admin });

            var r = Sut().AssignContract("ADM-1", Dto("2027-01-05", null), "ADM-1");

            r.Result.Outcome.Should().Be(ReviewOutcome.Forbidden);
            r.Result.Code.Should().Be("FORBIDDEN_ROLE");
        }

        [Fact]
        public void Assign_EndBeforeStart_Returns400()
        {
            Sut().AssignContract("EMP-2", Dto("2027-01-05", "2027-01-04"), "ADM-1").Result.Outcome.Should().Be(ReviewOutcome.BadRequest);
        }

        [Theory]
        [InlineData("NOPE", "C-NEW")]
        [InlineData("EMP-2", "NOPE")]
        public void Assign_UnknownEmployeeOrPost_Returns404(string emp, string contract)
        {
            Sut().AssignContract(emp, Dto("2027-01-05", null, contract), "ADM-1").Result.Outcome.Should().Be(ReviewOutcome.NotFound);
        }

        // ── Fin anticipée ───────────────────────────────────────────────────

        private void GivenAssignment(string? end) =>
            _employees.Setup(x => x.GetAssignment("EMP-2", "C-OLD")).Returns(new EmployeesContracts
            {
                EmpCode = "EMP-2", ContractCode = "C-OLD", RealStartingDate = new DateOnly(2026, 1, 5),
                RealEndDate = end is null ? null : DateOnly.Parse(end), RealSalary = "1", AssignedByCode = "ADM-1",
                Employee = Prof, Contract = new Contracts { Code = "C-OLD", GrantedRole = UserRole.Professor }
            });

        [Theory]
        [InlineData(null, "2027-03-31")]           // sans date de fin : on en fixe une
        [InlineData("2027-12-20", "2027-03-31")]   // raccourcie
        [InlineData("2027-12-20", "2026-11-01")]   // date passée (départ saisi après coup) : grâce depuis le 1er novembre
        public void End_Shortens(string? currentEnd, string newEnd)
        {
            GivenAssignment(currentEnd);

            var r = Sut().EndContract("EMP-2", "C-OLD", new EndContractDto { RealEndDate = DateOnly.Parse(newEnd) });

            r.Result.Outcome.Should().Be(ReviewOutcome.Ok);
            r.Assignment!.RealEndDate.Should().Be(DateOnly.Parse(newEnd));
            _employees.Verify(x => x.UpdateAssignment(It.IsAny<EmployeesContracts>()), Times.Once);
        }

        [Fact]
        public void End_OldPastDate_IsEnded()
        {
            GivenAssignment(null);

            var r = Sut().EndContract("EMP-2", "C-OLD", new EndContractDto { RealEndDate = new DateOnly(2026, 11, 1) });

            r.Assignment!.Status.Should().Be(AssignmentStatus.Ended);   // le 3 décembre : fin + 32 jours, grâce dépassée
        }

        [Fact]
        public void End_RecentPastDate_IsInGrace()
        {
            GivenAssignment(null);

            var r = Sut().EndContract("EMP-2", "C-OLD", new EndContractDto { RealEndDate = new DateOnly(2026, 11, 10) });

            r.Assignment!.Status.Should().Be(AssignmentStatus.Grace);   // le 3 décembre : fin + 23 jours
        }

        [Theory]
        [InlineData("2027-12-20", "2028-01-31")]   // prolonger : refusé ici
        [InlineData(null, "2026-01-04")]           // avant le début
        public void End_InvalidDate_Returns400(string? currentEnd, string newEnd)
        {
            GivenAssignment(currentEnd);

            var r = Sut().EndContract("EMP-2", "C-OLD", new EndContractDto { RealEndDate = DateOnly.Parse(newEnd) });

            r.Result.Outcome.Should().Be(ReviewOutcome.BadRequest);
            _employees.Verify(x => x.UpdateAssignment(It.IsAny<EmployeesContracts>()), Times.Never);
        }

        [Fact]
        public void End_UnknownAssignment_Returns404()
        {
            Sut().EndContract("EMP-2", "NOPE", new EndContractDto { RealEndDate = new DateOnly(2027, 1, 1) })
                .Result.Outcome.Should().Be(ReviewOutcome.NotFound);
        }

        // ── Code employé ─────────────────────────────────────────────────────


        [Fact]
        public void GenerateCode_StartsWithFirst3LettersOfLastName_Uppercased()
        {
            var result = _sut.GenerateCode("dupont", "marie", new DateOnly(1990, 6, 15), 'F', UserRole.Professor, new DateOnly(2020, 1, 1));
            result.Should().StartWith("DUP");
        }

        [Fact]
        public void GenerateCode_ContainsFirstLetterOfFirstName_Uppercased()
        {
            var result = _sut.GenerateCode("dupont", "marie", new DateOnly(1990, 6, 15), 'F', UserRole.Professor, new DateOnly(2020, 1, 1));
            result.Should().Contain("M");
        }

        // ── Année de naissance — day += 62 si >= 2000 ────────────────────────

        [Fact]
        public void GenerateCode_AddsSixtyTwoToDay_WhenBornAfter2000()
        {
            var result = _sut.GenerateCode("dupont", "marie", new DateOnly(2001, 6, 15), 'F', UserRole.Professor, new DateOnly(2020, 1, 1));
            result.Should().Contain("77");
        }

        [Fact]
        public void GenerateCode_DoesNotAddSixtyTwo_WhenBornBefore2000()
        {
            var result = _sut.GenerateCode("dupont", "marie", new DateOnly(1990, 6, 15), 'F', UserRole.Professor, new DateOnly(2020, 1, 1));
            result.Should().Contain("15");
        }

        [Fact]
        public void GenerateCode_BoundaryYear2000_AddsSixtyTwoToDay()
        {
            var result = _sut.GenerateCode("dupont", "marie", new DateOnly(2000, 6, 15), 'F', UserRole.Professor, new DateOnly(2020, 1, 1));
            result.Should().Contain("77");
        }

        // ── Sexe → ajout au mois ─────────────────────────────────────────────

        [Theory]
        [InlineData('F', 6, 39)]  // 6 + 33 = 39
        [InlineData('M', 6, 18)]  // 6 + 12 = 18
        [InlineData('O', 6, 11)]  // 6 + 5  = 11
        [InlineData('-', 6, 77)]  // 6 + 71 = 77
        public void GenerateCode_AddsCorrectValueToMonth_BySexe(char sexe, int month, int expectedMonth)
        {
            var result = _sut.GenerateCode("dupont", "marie", new DateOnly(1990, month, 15), sexe, UserRole.Professor, new DateOnly(2020, 1, 1));
            result.Should().Contain(expectedMonth.ToString("D2"));
        }

        // ── Job → suffixe ────────────────────────────────────────────────────

        [Theory]
        [InlineData(UserRole.Director, "DG")]
        [InlineData(UserRole.Admin, "AD")]
        [InlineData(UserRole.Professor, "PF")]
        [InlineData(UserRole.Secretary, "SC")]
        [InlineData(UserRole.Cashier, "CS")]
        public void GenerateCode_AppendsCorrectJobSuffix(UserRole job, string expectedSuffix)
        {
            var result = _sut.GenerateCode("dupont", "marie", new DateOnly(1990, 6, 15), 'M', job, new DateOnly(2020, 1, 1));
            result.Should().Contain(expectedSuffix);
        }

        // ── Séniorité ────────────────────────────────────────────────────────

        [Fact]
        public void GenerateCode_AppendsSeniority_AsYearsSinceStartingDate()
        {
            var startingDate = new DateOnly(DateTime.Today.Year - 5, 1, 1);
            var result = _sut.GenerateCode("dupont", "marie", new DateOnly(1990, 6, 15), 'M', UserRole.Admin, startingDate);
            result.Should().EndWith("5");
        }

        [Fact]
        public void GenerateCode_AppendZeroSeniority_WhenStartedThisYear()
        {
            var startingDate = new DateOnly(DateTime.Today.Year, 1, 1);
            var result = _sut.GenerateCode("dupont", "marie", new DateOnly(1990, 6, 15), 'M', UserRole.Admin, startingDate);
            result.Should().EndWith("0");
        }

        // ── Test de code complet ──────────────────────────────────────────────
        // Vérifie le résultat final bout en bout pour un cas connu

        [Fact]
        public void GenerateCode_ReturnsExpectedFullCode_ForKnownInput()
        {
            // Arrange
            // lastName: "dupont" → DUP
            // firstName: "marie" → M
            // birthDay: 1990-06-15, sexe M → day=15, month=6+12=18, year=1990
            // job: professor → PF
            // startingDate: 5 ans d'ancienneté
            var startingDate = new DateOnly(DateTime.Today.Year - 5, 1, 1);
            var expected = $"DUPM15181990PF5";

            // Act
            var result = _sut.GenerateCode("dupont", "marie", new DateOnly(1990, 6, 15), 'M', UserRole.Professor, startingDate);

            // Assert
            result.Should().Be(expected);
        }
    }
}
