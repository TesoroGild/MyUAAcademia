using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace databases
{
    // Tests de fumée : de vraies requêtes HTTP, une vraie connexion démo, un vrai cookie, de vraies lectures et écritures
    // en base. Aucun mock, aucun TestAuthHandler : si l'un de ces tests passe, le chemin complet fonctionne.
    [Collection(PostgresCollection.Name)]
    public class ApiSmokeTests(PostgresFixture postgres) : IDisposable
    {
        private readonly RealApiFactory _api = new(postgres.ConnectionString);

        public void Dispose() => _api.Dispose();

        private async Task<HttpClient> LoggedInAs(string role)
        {
            var client = _api.CreateBrowserLikeClient();
            var login = await client.PostAsJsonAsync("/api/Auth/demo-login", new { role });
            login.StatusCode.Should().Be(HttpStatusCode.OK, because: await login.Content.ReadAsStringAsync());
            return client;
        }

        private static async Task<JsonElement> BodyOf(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

        [Fact]
        public async Task NoSession_Returns401()
        {
            var response = await _api.CreateBrowserLikeClient().GetAsync("/api/Auth/reconnect");

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        // Connexion, puis le cookie émis est relu par l'API, qui va chercher le compte en base
        [Fact]
        public async Task DemoLogin_ThenReconnect_ReadsTheAccountFromTheDatabase()
        {
            var client = await LoggedInAs("professor");

            var response = await client.GetAsync("/api/Auth/reconnect");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            (await BodyOf(response)).GetProperty("code").GetString().Should().Be("DEMO-PRO-001");
        }

        // Une vraie écriture déclenchée par une requête : le compteur des connexions démo
        [Fact]
        public async Task DemoLogin_IsCountedInTheDatabase()
        {
            await using var db = postgres.NewContext();
            var before = await db.DemoLoginDailies.SumAsync(d => d.Count);

            await LoggedInAs("director");

            (await db.DemoLoginDailies.AsNoTracking().SumAsync(d => d.Count)).Should().Be(before + 1);
        }

        [Fact]
        public async Task DemoStudent_ReadsOwnRecord_ButNotAnotherStudents()
        {
            var client = await LoggedInAs("student");

            (await client.GetAsync("/api/User/students/DEMO-STU-001")).StatusCode.Should().Be(HttpStatusCode.OK);

            var other = await client.GetAsync("/api/User/students/DEMO-STU-002");
            other.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await BodyOf(other)).GetProperty("code").GetString().Should().Be("NOT_OWNER");
        }

        // Les claims du vrai jeton portent bien le statut démo
        [Fact]
        public async Task DemoAdmin_IsRefusedTheDemoStatistics()
        {
            var client = await LoggedInAs("admin");

            var response = await client.GetAsync("/api/Auth/demo-stats");

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await BodyOf(response)).GetProperty("code").GetString().Should().Be("DEMO_ACCOUNT");
        }

        // Écriture complète : requête → contrôleur → repository → PostgreSQL, puis relecture directe en base
        [Fact]
        public async Task DemoSecretary_UpdatesADemoStudent_AndTheDatabaseChanges()
        {
            var client = await LoggedInAs("secretary");

            var response = await client.PutAsJsonAsync("/api/User/students",
                new { permanentCode = "DEMO-STU-001", phoneNumber = "+15145550199" });

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            await using var db = postgres.NewContext();
            (await db.Users.AsNoTracking().Where(u => u.PermanentCode == "DEMO-STU-001").Select(u => u.PhoneNumber).SingleAsync())
                .Should().Be("+15145550199");
        }
    }
}
