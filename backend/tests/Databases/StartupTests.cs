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

            // Et la démo a de quoi montrer : séances du professeur démo, cours suivis par l'étudiant démo
            (await db.ClassesCourses.CountAsync(cc => cc.TaughtBy == "DEMO-PRO-001")).Should().BeGreaterThan(0);
            (await db.UserCourses.CountAsync(uc => uc.PermanentCode == "DEMO-STU-001")).Should().BeGreaterThan(0);
        }

        // Le front l'appelle au chargement pour réveiller l'API et la base, et afficher un message d'attente
        [Fact]
        public async Task Health_AnswersOnceTheDatabaseIsReachable()
        {
            using var api = new RealApiFactory(postgres.ConnectionString);

            var response = await api.CreateBrowserLikeClient().GetAsync("/api/health");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var body = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
            body.GetProperty("success").GetBoolean().Should().BeTrue();
        }

        [Fact]
        public async Task Health_WithoutADatabase_Returns503()
        {
            using var api = new RealApiFactory(FreshDatabase("health_without_database"));

            var response = await api.CreateBrowserLikeClient().GetAsync("/api/health");

            response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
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
