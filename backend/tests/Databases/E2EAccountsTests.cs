using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Services;
using Npgsql;
using System.Net;
using System.Net.Http.Json;

namespace databases
{
    // Le compte admin E2E ne doit exister qu'en Testing, sur demande explicite : jamais en production
    [Collection(PostgresCollection.Name)]
    public class E2EAccountsTests(PostgresFixture postgres)
    {
        private const string Password = "E2e-Admin-Password-2026!";

        private static readonly Dictionary<string, string> Enabled = new()
        {
            ["Seed:E2EAccounts"] = "true",
            ["Seed:E2EAdminPassword"] = Password
        };

        private string FreshDatabase(string name) =>
            new NpgsqlConnectionStringBuilder(postgres.ConnectionString) { Database = name }.ToString();

        private static IConfiguration Config(Dictionary<string, string?> values) =>
            new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        private static IHostEnvironment Env(string name) => new HostingEnvironment { EnvironmentName = name };

        [Fact]
        public async Task Testing_WithTheSetting_CreatesARealAdmin_ThatCanLogIn()
        {
            var connectionString = FreshDatabase("e2e_account_enabled");
            using var api = new RealApiFactory(connectionString, migrateOnStartup: true, settings: Enabled);

            var login = await api.CreateBrowserLikeClient().PostAsJsonAsync("/api/Auth/login",
                new { code = E2EAccounts.AdminCode, pwd = Password });

            login.StatusCode.Should().Be(HttpStatusCode.OK, because: await login.Content.ReadAsStringAsync());
            await using var db = PostgresFixture.NewContext(connectionString);
            (await db.Employees.SingleAsync(e => e.Code == E2EAccounts.AdminCode)).IsDemo.Should().BeFalse();
        }

        [Fact]
        public async Task Testing_WithoutTheSetting_CreatesNothing()
        {
            var connectionString = FreshDatabase("e2e_account_disabled");
            using var api = new RealApiFactory(connectionString, migrateOnStartup: true);

            await api.CreateBrowserLikeClient().GetAsync("/api/Auth/reconnect");   // démarre l'API (migrations + seed)

            await using var db = PostgresFixture.NewContext(connectionString);
            (await db.Employees.AnyAsync(e => e.Code == E2EAccounts.AdminCode)).Should().BeFalse();
        }

        // Le verrou qui protège la production : même avec le réglage et un mot de passe, rien n'est créé
        [Fact]
        public async Task Production_WithTheSetting_CreatesNothing()
        {
            await using var db = postgres.NewContext();
            await using var tx = await db.Database.BeginTransactionAsync();

            var message = E2EAccounts.Apply(db, new AuthService(null!, null!), Config(Enabled.ToDictionary(k => k.Key, v => (string?)v.Value)), Env("Production"));

            message.Should().Contain("ignoré");
            (await db.Employees.AnyAsync(e => e.Code == E2EAccounts.AdminCode)).Should().BeFalse();
        }

        [Fact]
        public async Task Testing_WithAWeakPassword_RefusesToStart()
        {
            await using var db = postgres.NewContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var weak = Config(new() { ["Seed:E2EAccounts"] = "true", ["Seed:E2EAdminPassword"] = "court" });

            var apply = () => E2EAccounts.Apply(db, new AuthService(null!, null!), weak, Env("Testing"));

            apply.Should().Throw<InvalidOperationException>();
            (await db.Employees.AnyAsync(e => e.Code == E2EAccounts.AdminCode)).Should().BeFalse();
        }
    }
}
