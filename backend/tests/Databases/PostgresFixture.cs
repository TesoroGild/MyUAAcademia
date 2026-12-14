using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Services;
using Testcontainers.PostgreSql;

namespace databases
{
    // Un vrai PostgreSQL 18 (même version que la CI), créé vide pour la série de tests,
    // puis rempli uniquement par les migrations EF et le seed de l'application, comme en production.
    public class PostgresFixture : IAsyncLifetime
    {
        private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
            .WithImage("postgres:18")
            .Build();

        public string ConnectionString => _container.GetConnectionString();

        public DataContext NewContext() => NewContext(ConnectionString);

        public static DataContext NewContext(string connectionString) =>
            new(new DbContextOptionsBuilder<DataContext>()
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .Options);

        public async Task InitializeAsync()
        {
            await _container.StartAsync();

            await using var db = NewContext();
            await db.Database.MigrateAsync();

            // HashPassword n'utilise pas les repositories : le seed n'a besoin de rien d'autre
            new Seed(db, new AuthService(null!, null!)).SeedDataContext();
        }

        public Task DisposeAsync() => _container.DisposeAsync().AsTask();
    }

    // Un seul conteneur pour toutes les classes de tests de la collection
    [CollectionDefinition(Name)]
    public class PostgresCollection : ICollectionFixture<PostgresFixture>
    {
        public const string Name = "postgres";
    }
}
