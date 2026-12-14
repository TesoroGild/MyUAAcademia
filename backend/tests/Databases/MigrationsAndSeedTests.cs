using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Authorization;
using MyUAAcademiaB.Data;

namespace databases
{
    // Ce que les tests avec mocks ne peuvent pas voir : le schéma réel, les données réellement stockées
    [Collection(PostgresCollection.Name)]
    public class MigrationsAndSeedTests(PostgresFixture postgres)
    {
        [Fact]
        public async Task EveryMigration_AppliesOnAnEmptyDatabase()
        {
            await using var db = postgres.NewContext();

            (await db.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
            (await db.Database.GetAppliedMigrationsAsync()).Should().Equal(db.Database.GetMigrations());
        }

        [Fact]
        public async Task Seed_CreatesEveryDemoAccount_MarkedAsDemo()
        {
            await using var db = postgres.NewContext();

            foreach (var (role, codes) in DemoAccounts.Codes)
                foreach (var code in codes)
                {
                    var isDemo = role == "student"
                        ? await db.Users.Where(u => u.PermanentCode == code).Select(u => (bool?)u.IsDemo).SingleOrDefaultAsync()
                        : await db.Employees.Where(e => e.Code == code).Select(e => (bool?)e.IsDemo).SingleOrDefaultAsync();

                    isDemo.Should().BeTrue(because: $"{code} doit exister et être un compte démo");
                }
        }

        // Le seed tourne à chaque démarrage de l'API : il ne doit jamais dupliquer ni planter
        [Fact]
        public async Task Seed_RunTwice_ChangesNothing()
        {
            await using var db = postgres.NewContext();
            var employees = await db.Employees.CountAsync();
            var students = await db.Users.CountAsync();

            new MyUAAcademiaB.Seed(db, new MyUAAcademiaB.Services.AuthService(null!, null!)).SeedDataContext();

            (await db.Employees.CountAsync()).Should().Be(employees);
            (await db.Users.CountAsync()).Should().Be(students);
        }
    }
}
