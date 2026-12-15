using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyUAAcademiaB.Data;

namespace databases
{
    // L'API entière, branchée sur le vrai PostgreSQL du conteneur : vrais repositories, vraie authentification JWT,
    // vrai cookie de session. Seule la base change par rapport à la production (et aucune autre substitution).
    public class RealApiFactory(string connectionString, bool migrateOnStartup = false,
        string environment = "Testing", IDictionary<string, string>? settings = null) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // Testing : pas de migrations ni de seed au démarrage (la fixture les a faits), pas de limitation par IP
            builder.UseEnvironment(environment);
            builder.UseSetting("hostBuilder:reloadConfigOnChange", "false");
            builder.UseSetting("FRONTEND_URL", "http://localhost:5173");
            builder.UseSetting("Key", "real-db-tests-secret-key-at-least-32-characters");
            builder.UseSetting("Issuer", "MyUA-Test");
            builder.UseSetting("ExpiryHours", "2");
            builder.UseSetting("Demo:Enabled", "true");
            if (migrateOnStartup) builder.UseSetting("Database:MigrateOnStartup", "true");
            foreach (var (key, value) in settings ?? new Dictionary<string, string>()) builder.UseSetting(key, value);

            builder.ConfigureServices(services =>
            {
                // Program lit DATABASE_URL hors développement : on branche directement le conteneur
                var registrations = services.Where(d =>
                    d.ServiceType == typeof(DataContext) ||
                    (d.ServiceType.IsGenericType && d.ServiceType.GenericTypeArguments.Contains(typeof(DataContext))))
                    .ToList();
                foreach (var d in registrations) services.Remove(d);

                services.AddDbContext<DataContext>(o => o.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());
            });
        }

        // https : le cookie de session est Secure, un client http ne le renverrait jamais
        public HttpClient CreateBrowserLikeClient() =>
            CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });
    }
}
