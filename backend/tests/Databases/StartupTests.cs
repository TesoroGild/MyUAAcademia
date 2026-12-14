using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Net;
using System.Net.Http.Json;

namespace databases
{
    // Le mode utilisé par la CI full-stack : l'API démarre seule sur un PostgreSQL vide et le prépare elle-même
    [Collection(PostgresCollection.Name)]
    public class StartupTests(PostgresFixture postgres)
    {
        private string FreshDatabase(string name) =>
            new NpgsqlConnectionStringBuilder(postgres.ConnectionString) { Database = name }.ToString();

        [Fact]
        public async Task MigrateOnStartup_PreparesAnEmptyDatabase_AndTheDemoWorks()
        {
            var connectionString = FreshDatabase("startup_with_migrations");
            using var api = new RealApiFactory(connectionString, migrateOnStartup: true);

            // Le premier client démarre l'API : migrations et seed s'exécutent avant la première requête
            var login = await api.CreateBrowserLikeClient().PostAsJsonAsync("/api/Auth/demo-login", new { role = "professor" });

            login.StatusCode.Should().Be(HttpStatusCode.OK, because: await login.Content.ReadAsStringAsync());
            await using var db = PostgresFixture.NewContext(connectionString);
            (await db.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
            (await db.Employees.AnyAsync(e => e.Code == "DEMO-PRO-001" && e.IsDemo)).Should().BeTrue();
        }

        // Sans le réglage, Testing ne touche pas à la base : les autres suites de tests gardent la main
        [Fact]
        public async Task WithoutTheSetting_TestingLeavesTheDatabaseAlone()
        {
            var connectionString = FreshDatabase("startup_without_migrations");
            using var api = new RealApiFactory(connectionString);

            await api.CreateBrowserLikeClient().GetAsync("/api/Auth/reconnect");   // démarre l'API

            await using var db = PostgresFixture.NewContext(connectionString);
            (await db.Database.CanConnectAsync()).Should().BeFalse(because: "la base n'a même pas été créée");
        }
    }
}
