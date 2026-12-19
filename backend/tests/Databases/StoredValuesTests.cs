using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;

namespace databases
{
    // Chaque test qui modifie la base le fait dans une transaction annulée : la base reste celle du seed
    [Collection(PostgresCollection.Name)]
    public class StoredValuesTests(PostgresFixture postgres)
    {
        [Fact]
        public async Task EveryStoredEnumValue_IsReadable()
        {
            await using var db = postgres.NewContext();

            (await EnumValueAudit.FindAsync(db)).Should().BeEmpty();
        }

        // Reproduit l'incident AWS du 2026-12-13 : une migration a renommé la colonne sans convertir « Canadien »
        [Fact]
        public async Task OldEnumValue_IsDetected_AndBreaksReading()
        {
            await using var db = postgres.NewContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("UPDATE employees SET legal_status = 'Canadien' WHERE code = 'DEMO-PRO-001'");

            var unreadable = await EnumValueAudit.FindAsync(db);

            unreadable.Should().ContainSingle().Which.Should().Be(
                new EnumValueAudit.Unreadable("employees", "legal_status", "Canadien", "LegalStatus"));
            await db.Invoking(d => d.Employees.AsNoTracking().ToListAsync()).Should().ThrowAsync<Exception>();
        }

        // Ce que le démarrage écrit dans les logs (Program.cs) quand une valeur ne se lit plus
        [Fact]
        public async Task OldEnumValue_IsDescribedForTheStartupLogs()
        {
            await using var db = postgres.NewContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("UPDATE employees SET legal_status = 'Canadien' WHERE code = 'DEMO-PRO-001'");

            EnumValueAudit.Describe(await EnumValueAudit.FindAsync(db)).Should()
                .Contain("employees.legal_status = « Canadien » (LegalStatus)").And.Contain("migration");
            EnumValueAudit.Describe([]).Should().BeNull();
        }

        // Sans la règle UTC, Npgsql refuse d'écrire une date sans fuseau dans un timestamptz
        [Fact]
        public async Task DateWithoutTimeZone_IsStored_AndReadBackAsUtc()
        {
            var written = new DateTime(2026, 10, 1, 12, 30, 0);   // Kind Unspecified, comme une date reçue en JSON
            await using var db = postgres.NewContext();
            await using var tx = await db.Database.BeginTransactionAsync();

            var employee = await db.Employees.SingleAsync(e => e.Code == "DEMO-PRO-001");
            employee.CreatedAt = written;
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var read = await db.Employees.AsNoTracking().Where(e => e.Code == "DEMO-PRO-001").Select(e => e.CreatedAt).SingleAsync();
            read.Kind.Should().Be(DateTimeKind.Utc);
            read.Ticks.Should().Be(written.Ticks);
        }
    }
}
