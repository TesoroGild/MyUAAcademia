using FluentAssertions;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Services;

namespace units.Services
{
    public class UserServiceTests
    {
        private readonly UserService _sut = new();

        // ── GenerateEmail ─────────────────────────────────────────────────────

        [Fact]
        public void GenerateEmail_ReturnsCorrectFormat()
        {
            var result = _sut.GenerateEmail("marie", "dupont");
            result.Should().Be("marie.dupont@myua.ca");
        }

        [Fact]
        public void GenerateEmail_IsLowercase()
        {
            var result = _sut.GenerateEmail("MARIE", "DUPONT");
            result.Should().Be("marie.dupont@myua.ca");
        }

        [Fact]
        public void GenerateEmail_ReplacesSpacesWithUnderscore_InFirstName()
        {
            var result = _sut.GenerateEmail("marie claire", "dupont");
            result.Should().Be("marie_claire.dupont@myua.ca");
        }

        [Fact]
        public void GenerateEmail_ContainsDomainMyua()
        {
            var result = _sut.GenerateEmail("marie", "dupont");
            result.Should().EndWith("@myua.ca");
        }

        // ── GenerateUniqueEmail ───────────────────────────────────────────────

        [Fact]
        public void GenerateUniqueEmail_Free_ReturnsTheBaseAddress()
        {
            _sut.GenerateUniqueEmail("Wei", "Chen", _ => false).Should().Be("wei.chen@myua.ca");
        }

        // Deux « Wei Chen » : le second reçoit un suffixe numérique
        [Fact]
        public void GenerateUniqueEmail_Taken_AddsASuffix()
        {
            var taken = new HashSet<string> { "wei.chen@myua.ca" };

            _sut.GenerateUniqueEmail("Wei", "Chen", taken.Contains).Should().Be("wei.chen2@myua.ca");
        }

        [Fact]
        public void GenerateUniqueEmail_SeveralTaken_TakesTheFirstFreeSuffix()
        {
            var taken = new HashSet<string> { "wei.chen@myua.ca", "wei.chen2@myua.ca" };

            _sut.GenerateUniqueEmail("Wei", "Chen", taken.Contains).Should().Be("wei.chen3@myua.ca");
        }

        // ── SetFirstPassword ──────────────────────────────────────────────────

        [Fact]
        public void SetFirstPasssword_ReturnsPasswordAcceptedByPolicy()
        {
            var result = _sut.SetFirstPasssword("dupont", "marie");

            PasswordPolicy.IsValid(result).Should().BeTrue();
        }

        [Fact]
        public void SetFirstPasssword_ReturnsOnlyLettersAndDigits()
        {
            var result = _sut.SetFirstPasssword("dupont", "marie");

            result.Should().MatchRegex("^[A-Za-z0-9]+$");
        }

        [Fact]
        public void SetFirstPasssword_TwoCalls_ReturnDifferentValues()
        {
            var first = _sut.SetFirstPasssword("dupont", "marie");
            var second = _sut.SetFirstPasssword("dupont", "marie");

            first.Should().NotBe(second);
        }

        [Fact]
        public void SetFirstPasssword_ShortNames_DoNotThrow()
        {
            var act = () => _sut.SetFirstPasssword("Li", "Wu");

            act.Should().NotThrow();
        }

        // ── GeneratePermanentCode ─────────────────────────────────────────────

        [Fact]
        public void GeneratePermanentCode_StartsWithFirst3LettersOfLastName_Uppercased()
        {
            var result = _sut.GeneratePermanentCode("dupont", "marie", new DateOnly(1990, 6, 15), 'M', new Random(42));
            result.Should().StartWith("DUP");
        }

        [Fact]
        public void GeneratePermanentCode_ContainsFirstLetterOfFirstName_Uppercased()
        {
            var result = _sut.GeneratePermanentCode("dupont", "marie", new DateOnly(1990, 6, 15), 'M', new Random(42));
            result[3].Should().Be('M');
        }

        [Fact]
        public void GeneratePermanentCode_AddsSixtyTwoToDay_WhenBornAfter2000()
        {
            var result = _sut.GeneratePermanentCode("dupont", "marie", new DateOnly(2001, 6, 15), 'M', new Random(42));
            result.Should().Contain("77");
        }

        [Fact]
        public void GeneratePermanentCode_DoesNotAddSixtyTwo_WhenBornBefore2000()
        {
            var result = _sut.GeneratePermanentCode("dupont", "marie", new DateOnly(1990, 6, 15), 'M', new Random(42));
            result.Should().Contain("15");
        }

        [Theory]
        [InlineData('F', 6, 56)]
        [InlineData('M', 6, 31)]
        [InlineData('O', 6, 16)]
        [InlineData('-', 6, 81)]
        public void GeneratePermanentCode_AddsCorrectValueToMonth_BySexe(char sexe, int month, int expectedMonth)
        {
            var result = _sut.GeneratePermanentCode("dupont", "marie", new DateOnly(1990, month, 15), sexe, new Random(42));
            result.Should().Contain(expectedMonth.ToString("D2"));
        }

        [Fact]
        public void GeneratePermanentCode_EndsWith2DigitNumber_FromRandom()
        {
            var result = _sut.GeneratePermanentCode("dupont", "marie", new DateOnly(1990, 6, 15), 'M', new Random(42));
            var lastTwo = result.Substring(result.Length - 2);
            int.TryParse(lastTwo, out int number).Should().BeTrue();
            number.Should().BeInRange(10, 99);
        }

        [Fact]
        public void GeneratePermanentCode_WithFixedSeed_ReturnsDeterministicResult()
        {
            var result1 = _sut.GeneratePermanentCode("dupont", "marie", new DateOnly(1990, 6, 15), 'M', new Random(42));
            var result2 = _sut.GeneratePermanentCode("dupont", "marie", new DateOnly(1990, 6, 15), 'M', new Random(42));

            result1.Should().Be(result2);
        }

        // ── AttachDossierInfo : programmes de chaque étudiant ─────────────────

        [Fact]
        public void AttachDossierInfo_AttachesPrograms_EmptyListWhenNone()
        {
            var students = new List<UserTDDto> { new() { PermanentCode = "A", LastName = "A" }, new() { PermanentCode = "B", LastName = "B" } };
            var programs = new Dictionary<string, List<StudentProgramSummaryDto>>
            {
                ["A"] = [new() { Title = "BAC-INF", Faculty = "Sciences", Status = ApplicationStatus.Enrolled }]
            };

            var result = _sut.AttachDossierInfo(students, new Dictionary<string, ApplicationCountsDto>(), null, programs);

            result.Single(s => s.PermanentCode == "A").Programs.Should().ContainSingle(p => p.Faculty == "Sciences");
            result.Single(s => s.PermanentCode == "B").Programs.Should().NotBeNull().And.BeEmpty();
        }
    }
}
