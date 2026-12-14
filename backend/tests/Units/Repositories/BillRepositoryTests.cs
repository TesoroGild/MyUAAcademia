using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Repository;

namespace units.Repositories
{
    public class BillRepositoryTests
    {
        private const string Student = "STU-1";

        private static DataContext NewContext() =>
            new(new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        private static Bills Bill(string year) => new()
        {
            PermanentCode = Student,
            SessionStudy = "Automne",
            YearStudy = year,
            DateOfIssue = DateTime.UtcNow,
            DeadLine = DateTime.UtcNow.AddMonths(1),
            Amount = 1000,
            AmountPaid = 0
        };

        // Même session, deux années : seule la facture de l'année demandée est payée
        [Fact]
        public async Task PayTheBill_PaysOnlyTheBillOfThatYear_AndRecordsWhen()
        {
            using var ctx = NewContext();
            ctx.Bills.AddRange(Bill("2025"), Bill("2026"));
            ctx.SaveChanges();

            var modified = await new BillRepository(ctx).PayTheBill(new BillToUpdateDto
            {
                PermanentCode = Student,
                SessionStudy = "Automne",
                YearStudy = "2026",
                AmountPaid = 1000
            });

            modified.Should().Be(1);
            var paid = ctx.Bills.Single(b => b.YearStudy == "2026");
            paid.AmountPaid.Should().Be(1000);
            paid.DateOfPaiement.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));

            var other = ctx.Bills.Single(b => b.YearStudy == "2025");
            other.AmountPaid.Should().Be(0);
            other.DateOfPaiement.Should().BeNull();
        }

        [Fact]
        public async Task PayTheBill_UnknownYear_ChangesNothing()
        {
            using var ctx = NewContext();
            ctx.Bills.Add(Bill("2025"));
            ctx.SaveChanges();

            var modified = await new BillRepository(ctx).PayTheBill(new BillToUpdateDto
            {
                PermanentCode = Student,
                SessionStudy = "Automne",
                YearStudy = "2026",
                AmountPaid = 1000
            });

            modified.Should().Be(0);
            ctx.Bills.Single().AmountPaid.Should().Be(0);
        }

        // Régression : la suppression d'une facture tombée à 0 $ n'était jamais enregistrée (SaveChanges manquant)
        [Fact]
        public void UpdateBill_AmountZero_DeletesTheBill_AndSavesIt()
        {
            using var ctx = NewContext();
            ctx.Bills.Add(Bill("2026"));
            ctx.SaveChanges();
            ctx.ChangeTracker.Clear();

            var zero = Bill("2026");
            zero.Amount = 0;

            new BillRepository(ctx).UpdateBill(zero).Should().Be(0);
            ctx.ChangeTracker.Clear();
            ctx.Bills.Should().BeEmpty();
        }

        [Fact]
        public void UpdateBill_PositiveAmount_UpdatesTheBill()
        {
            using var ctx = NewContext();
            ctx.Bills.Add(Bill("2026"));
            ctx.SaveChanges();
            ctx.ChangeTracker.Clear();

            var updated = Bill("2026");
            updated.Amount = 2500;

            new BillRepository(ctx).UpdateBill(updated).Should().Be(1);
            ctx.ChangeTracker.Clear();
            ctx.Bills.Single().Amount.Should().Be(2500);
        }
    }
}
