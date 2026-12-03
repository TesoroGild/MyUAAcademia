using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using MyUAAcademiaB;
using MyUAAcademiaB.Authorization;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace units
{
    // Avec la règle d'accès par contrat, un compte démo sans contrat ne pourrait plus se connecter
    public class SeedTests
    {
        private static DataContext NewContext() => new(new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        private static Seed NewSeed(DataContext ctx)
        {
            var auth = new Mock<IAuthService>();
            auth.Setup(x => x.HashPassword(It.IsAny<string>(), It.IsAny<string>())).Returns("hash");
            return new Seed(ctx, auth.Object);
        }

        private static string[] NonAdminDemoCodes() =>
            [.. DemoAccounts.Codes["director"], .. DemoAccounts.Codes["secretary"], .. DemoAccounts.Codes["professor"]];

        [Fact]
        public void Seed_GivesEachNonAdminDemoEmployeeOneOpenContract_AdminsNone()
        {
            using var ctx = NewContext();

            NewSeed(ctx).SeedDataContext();

            foreach (var code in NonAdminDemoCodes())
            {
                var assignments = ctx.EmployeesContracts.Where(ec => ec.EmpCode == code).ToList();
                assignments.Should().ContainSingle(because: code);
                assignments[0].RealEndDate.Should().BeNull();
                assignments[0].RealStartingDate.Should().BeBefore(DateOnly.FromDateTime(DateTime.UtcNow));
                assignments[0].AssignedByCode.Should().Be(DemoAccounts.Codes["admin"][0]);
            }
            ctx.EmployeesContracts.Any(ec => DemoAccounts.Codes["admin"].Contains(ec.EmpCode)).Should().BeFalse();
            ctx.Employees.Any(e => e.IsSuspended).Should().BeFalse();
        }

        [Fact]
        public void Seed_RunTwice_DoesNotDuplicateContracts()
        {
            using var ctx = NewContext();

            NewSeed(ctx).SeedDataContext();
            NewSeed(ctx).SeedDataContext();

            ctx.EmployeesContracts.Count().Should().Be(NonAdminDemoCodes().Length);
            ctx.Contracts.Count(c => c.Code.StartsWith("DEMO-CTR-")).Should().Be(3);
        }

        // Base déjà remplie avant les contrats : les comptes démo existants reçoivent leur contrat
        [Fact]
        public void Seed_ExistingDemoEmployeeWithoutContract_GetsOne()
        {
            using var ctx = NewContext();
            NewSeed(ctx).SeedDataContext();
            ctx.EmployeesContracts.RemoveRange(ctx.EmployeesContracts);
            ctx.SaveChanges();

            NewSeed(ctx).SeedDataContext();

            ctx.EmployeesContracts.Select(ec => ec.EmpCode).Should().BeEquivalentTo(NonAdminDemoCodes());
        }
    

        // Le rôle vient du poste : chaque poste démo donne le rôle de ses comptes
        [Fact]
        public void Seed_DemoContractsGrantTheirRole()
        {
            using var ctx = NewContext();

            NewSeed(ctx).SeedDataContext();

            ctx.Contracts.Single(c => c.Code == "DEMO-CTR-DIR").GrantedRole.Should().Be(UserRole.Director);
            ctx.Contracts.Single(c => c.Code == "DEMO-CTR-SEC").GrantedRole.Should().Be(UserRole.Secretary);
            ctx.Contracts.Single(c => c.Code == "DEMO-CTR-PRO").GrantedRole.Should().Be(UserRole.Professor);
        }

        // Postes démo créés avant GrantedRole : la migration les met à Professor, le seed corrige
        [Fact]
        public void Seed_ExistingDemoContractWithDefaultRole_IsCorrected()
        {
            using var ctx = NewContext();
            NewSeed(ctx).SeedDataContext();
            ctx.Contracts.Single(c => c.Code == "DEMO-CTR-DIR").GrantedRole = UserRole.Professor;
            ctx.SaveChanges();

            NewSeed(ctx).SeedDataContext();

            ctx.Contracts.Single(c => c.Code == "DEMO-CTR-DIR").GrantedRole.Should().Be(UserRole.Director);
        }
    }
}
