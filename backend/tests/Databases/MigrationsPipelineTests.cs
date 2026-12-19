using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using Npgsql;

namespace databases
{
    // Le pipeline applique les migrations avant de déployer (bundle EF, qui passe par DataContextFactory) ;
    // l'API, démarrée avec Database__MigrateOnStartup=false, refuse un schéma en retard.
    [Collection(PostgresCollection.Name)]
    public class MigrationsPipelineTests(PostgresFixture postgres)
    {
        private string FreshDatabase(string name) =>
            new NpgsqlConnectionStringBuilder(postgres.ConnectionString) { Database = name }.ToString();

        [Fact]
        public async Task PendingMigrations_OnAnEmptyDatabase_AreReported()
        {
            await using var db = PostgresFixture.NewContext(FreshDatabase("pipeline_not_migrated"));

            StartupDatabase.PendingMigrationsProblem(db).Should().StartWith("Migrations non appliquées");
        }

        [Fact]
        public async Task PendingMigrations_OnAMigratedDatabase_AreNone()
        {
            await using var db = postgres.NewContext();

            StartupDatabase.PendingMigrationsProblem(db).Should().BeNull();
        }

        // Ce que fait le bundle : un contexte créé sans l'API, qui migre une base vide jusqu'au bout
        [Fact]
        public async Task DesignTimeFactory_MigratesAnEmptyDatabase_WithTheSameSchemaAsTheApi()
        {
            var connectionString = FreshDatabase("pipeline_factory");
            var previous = Environment.GetEnvironmentVariable("MIGRATIONS_CONNECTION");
            Environment.SetEnvironmentVariable("MIGRATIONS_CONNECTION", connectionString);
            try
            {
                await using (var db = new DataContextFactory().CreateDbContext([]))
                    await db.Database.MigrateAsync();
            }
            finally
            {
                Environment.SetEnvironmentVariable("MIGRATIONS_CONNECTION", previous);
            }

            // Relue par le contexte de l'API : même historique (table et schéma), plus rien en attente
            await using var api = PostgresFixture.NewContext(connectionString);
            StartupDatabase.PendingMigrationsProblem(api).Should().BeNull();
            (await api.Employees.CountAsync()).Should().Be(0);
        }
    }
}
