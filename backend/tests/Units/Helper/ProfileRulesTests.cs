using FluentAssertions;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;

namespace units.Helper
{
    public class ProfileRulesTests
    {
        private static readonly DateOnly Today = new(2026, 12, 2);

        // Âge révolu, bornes incluses (règle convenue avec le front)
        [Theory]
        [InlineData("2010-12-02", true)]    // 16 ans aujourd'hui : accepté
        [InlineData("2010-12-03", false)]   // 16 ans demain : refusé
        [InlineData("1925-12-03", true)]    // 100 ans, 101 demain : accepté
        [InlineData("1925-12-02", false)]   // 101 ans aujourd'hui : refusé
        [InlineData("2026-12-03", false)]   // dans le futur
        public void CheckBirthDay_Student_Bounds(string birth, bool accepted)
        {
            var error = ProfileRules.CheckBirthDay(DateOnly.Parse(birth), Today, ProfileRules.StudentMinAge);

            (error is null).Should().Be(accepted, because: error);
        }

        [Theory]
        [InlineData("2008-12-02", true)]    // 18 ans aujourd'hui
        [InlineData("2008-12-03", false)]   // 17 ans
        public void CheckBirthDay_Employee_MinAgeIs18(string birth, bool accepted)
        {
            var error = ProfileRules.CheckBirthDay(DateOnly.Parse(birth), Today, ProfileRules.EmployeeMinAge);

            (error is null).Should().Be(accepted, because: error);
        }

        // Né un 29 février : l'anniversaire compte le 1er mars les années non bissextiles
        [Theory]
        [InlineData("2025-02-28", 16)]
        [InlineData("2025-03-01", 17)]
        [InlineData("2028-02-28", 19)]
        [InlineData("2028-02-29", 20)]
        public void AgeOn_LeapDayBirth(string today, int expected)
        {
            ProfileRules.AgeOn(new DateOnly(2008, 2, 29), DateOnly.Parse(today)).Should().Be(expected);
        }

        [Theory]
        [InlineData('F', true)]
        [InlineData('M', true)]
        [InlineData('O', true)]
        [InlineData('-', true)]
        [InlineData('X', false)]
        [InlineData('f', false)]
        public void CheckSexe(char sexe, bool accepted)
        {
            (ProfileRules.CheckSexe(sexe) is null).Should().Be(accepted);
        }

        [Fact]
        public void CheckSexe_NotSent_IsAccepted()
        {
            ProfileRules.CheckSexe(null).Should().BeNull();
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData("", true)]                       // non envoyé
        [InlineData("wei.chen@example.com", true)]
        [InlineData("pas-un-courriel", false)]
        public void CheckPersonalEmail(string? email, bool accepted)
        {
            (ProfileRules.CheckPersonalEmail(email) is null).Should().Be(accepted);
        }

        [Theory]
        [InlineData(null, "Chen", false)]
        [InlineData("", "Chen", false)]
        [InlineData(" Chen ", "Chen", false)]        // espaces de bord ignorés
        [InlineData("chen", "Chen", true)]           // la casse compte (correction d'une majuscule)
        [InlineData("Chan", "Chen", true)]
        public void Differs_Text(string? sent, string current, bool expected)
        {
            ProfileRules.Differs(sent, current).Should().Be(expected);
        }

        [Fact]
        public void Differs_Values()
        {
            ProfileRules.Differs<LegalStatus>(null, LegalStatus.Citizen).Should().BeFalse();
            ProfileRules.Differs<LegalStatus>(LegalStatus.Citizen, LegalStatus.Citizen).Should().BeFalse();
            ProfileRules.Differs<LegalStatus>(LegalStatus.WorkPermit, LegalStatus.Citizen).Should().BeTrue();
        }
    }
}
