using FluentAssertions;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Models;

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


        // ── Accès et rôle courant ───────────────────────────────────────────

        private static readonly DateOnly Today = new(2026, 12, 3);

        private static EmployeesContracts A(string code, string start, string? end, UserRole role = UserRole.Professor) => new()
        {
            EmpCode = "E",
            ContractCode = code,
            RealStartingDate = DateOnly.Parse(start),
            RealEndDate = end is null ? null : DateOnly.Parse(end),
            RealSalary = "1",
            AssignedByCode = "A",
            Contract = new Contracts { Code = code, GrantedRole = role }
        };

        // Nouvelle attribution commencée pendant la grâce de l'ancienne : celle en poste donne le rôle
        [Fact]
        public void CurrentAssignment_PrefersTheActiveOneOverTheGrace()
        {
            var current = EmploymentRules.CurrentAssignment(
                [A("OLD", "2025-01-05", "2026-11-20"), A("NEW", "2026-11-21", null, UserRole.Director)], Today);

            current!.ContractCode.Should().Be("NEW");
        }

        [Fact]
        public void CurrentAssignment_GraceOnly_ReturnsIt()
        {
            EmploymentRules.CurrentAssignment([A("OLD", "2025-01-05", "2026-11-20")], Today)!.ContractCode.Should().Be("OLD");
        }

        // Direction attribuée à l'avance : ne compte pas avant sa date de début
        [Fact]
        public void CurrentAssignment_UpcomingIsIgnored()
        {
            var current = EmploymentRules.CurrentAssignment(
                [A("PROF", "2025-01-05", null), A("DIR", "2026-12-24", null, UserRole.Director)], Today);

            current!.ContractCode.Should().Be("PROF");
            EmploymentRules.CurrentAssignment([A("DIR", "2026-12-24", null)], Today).Should().BeNull();
        }

        [Fact]
        public void HasAccess_And_IsOnDuty()
        {
            var prof = new Employees { Code = "E", UserRole = UserRole.Professor };
            var grace = new[] { A("OLD", "2025-01-05", "2026-11-20") };

            EmploymentRules.HasAccess(prof, grace, Today).Should().BeTrue();          // grâce comprise
            EmploymentRules.IsOnDuty(grace, Today).Should().BeFalse();                // mais hors poste
            EmploymentRules.HasAccess(prof, [A("OLD", "2025-01-05", "2026-10-01")], Today).Should().BeFalse();
            EmploymentRules.HasAccess(new Employees { UserRole = UserRole.Admin }, [], Today).Should().BeTrue();
            EmploymentRules.HasAccess(new Employees { UserRole = UserRole.Admin, IsSuspended = true }, [], Today).Should().BeFalse();
        }
    }
}
