using FluentAssertions;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;

namespace units.Helper
{
    public class EmploymentRulesTests
    {
        private static readonly DateOnly Start = new(2026, 1, 5);
        private static readonly DateOnly End = new(2026, 6, 30);

        [Theory]
        [InlineData("2026-01-04", AssignmentStatus.Upcoming)]   // la veille du début
        [InlineData("2026-01-05", AssignmentStatus.Active)]     // le jour du début
        [InlineData("2026-06-30", AssignmentStatus.Active)]     // le jour de la fin
        [InlineData("2026-07-30", AssignmentStatus.Grace)]      // fin + 30 jours : encore la grâce
        [InlineData("2026-07-31", AssignmentStatus.Ended)]      // fin + 31 jours
        public void Status_WithEndDate(string today, AssignmentStatus expected)
        {
            EmploymentRules.Status(Start, End, DateOnly.Parse(today)).Should().Be(expected);
        }

        [Fact]
        public void Status_WithoutEndDate_StaysActive()
        {
            EmploymentRules.Status(Start, null, new DateOnly(2040, 1, 1)).Should().Be(AssignmentStatus.Active);
        }

        [Theory]
        [InlineData("2026-06-30", null, true)]           // commence le dernier jour de l'autre : même jour en poste
        [InlineData("2026-07-01", null, false)]          // commence le lendemain : pas de chevauchement (grâce ignorée)
        [InlineData("2025-01-01", "2026-01-04", false)]  // finit la veille
        [InlineData("2025-01-01", "2026-01-05", true)]   // finit le jour du début
        [InlineData("2025-01-01", null, true)]           // sans date de fin, commencé avant
        public void Overlaps_WithAClosedAssignment(string otherStart, string? otherEnd, bool expected)
        {
            var oEnd = otherEnd is null ? (DateOnly?)null : DateOnly.Parse(otherEnd);

            EmploymentRules.Overlaps(Start, End, DateOnly.Parse(otherStart), oEnd).Should().Be(expected);
        }

        [Fact]
        public void Overlaps_OpenEndedAssignment_OverlapsAnyLaterOne()
        {
            EmploymentRules.Overlaps(Start, null, new DateOnly(2030, 1, 1), new DateOnly(2030, 2, 1)).Should().BeTrue();
        }

        [Theory]
        [InlineData("2026-01-05", true)]   // fin = début : un jour, accepté
        [InlineData("2026-01-04", false)]
        public void CheckDates(string end, bool accepted)
        {
            (EmploymentRules.CheckDates(Start, DateOnly.Parse(end)) is null).Should().Be(accepted);
        }
    }
}
