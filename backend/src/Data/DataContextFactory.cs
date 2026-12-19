using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MyUAAcademiaB.Data
{
    // Pour les outils EF (dotnet ef, bundle de migrations du pipeline) : un DataContext sans démarrer l'API,
    // qui exigerait tous ses secrets. Mêmes réglages que Program.cs (assembly, table d'historique, snake_case).
    // Connexion : l'option --connection des outils ; sinon MIGRATIONS_CONNECTION ; sinon DefaultConnection
    // (appsettings.Development.json, en local).
    public class DataContextFactory : IDesignTimeDbContextFactory<DataContext>
    {
        public DataContext CreateDbContext(string[] args)
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .Build();

            var connection = Environment.GetEnvironmentVariable("MIGRATIONS_CONNECTION")
                ?? configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Database=myua";

            var options = new DbContextOptionsBuilder<DataContext>()
                .UseNpgsql(connection, x =>
                {
                    x.MigrationsAssembly("MyUAAcademiaB");
                    x.MigrationsHistoryTable("__EFMigrationsHistory", "public");
                })
                .UseSnakeCaseNamingConvention()
                .Options;

            return new DataContext(options);
        }
    }
}
