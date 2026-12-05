using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Repository;

namespace units.Repositories
{
    public class ContractRepositoryTests
    {
        private static DataContext NewContext() => new(new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        private static Contracts Contract(string code) => new()
        {
            Code = code,
            JobTitle = "Poste",
            Department = "Informatique",
            Faculty = "Sciences",
            Description = "d",
            Availability = "a",
            BaseSalary = "1",
            MaximumWage = "2",
            MinimumWage = 1,
            NumberOfHours = 35,
            StartingDate = new DateOnly(2026, 1, 1),
            TypeOfEmployment = EmploymentType.FullTime,
            TypeOfOffer = OfferType.Permanent,
            WorkShift = WorkShift.Day,
            GrantedRole = UserRole.Professor
        };

        private static ContractRepository Repo(params string[] codes)
        {
            var ctx = NewContext();
            ctx.Contracts.AddRange(codes.Select(Contract));
            ctx.SaveChanges();
            return new ContractRepository(ctx);
        }

        // Régression : la séquence valait toujours 100, le deuxième poste identique plantait en 500
        [Fact]
        public void NextContractSequence_TakesTheNextNumberOfThePrefix()
        {
            Repo("11094100", "11094101", "12094100", "DEMO-CTR-DIR").NextContractSequence("11094").Should().Be(102);
        }

        [Fact]
        public void NextContractSequence_NewPrefix_StartsAt100()
        {
            Repo("11094100").NextContractSequence("11095").Should().Be(100);
        }

        [Fact]
        public void NextContractSequence_Exhausted_ReturnsNull()
        {
            Repo("11094999").NextContractSequence("11094").Should().BeNull();
        }
    }
}