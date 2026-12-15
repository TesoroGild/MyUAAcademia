using Microsoft.Extensions.Options;
using MyUAAcademiaB.Helper;

namespace MyUAAcademiaB.Demo
{
    // Remise à zéro de la démo chaque nuit, à 3 h (heure de Toronto).
    // Sur un hébergement qui s'endort (offre gratuite de Render), l'API dort souvent à 3 h :
    // la remise à zéro du démarrage prend alors le relais au réveil suivant.
    public class DemoResetService(IServiceProvider services, TimeProvider clock, IOptions<SessionsOptions> options,
        ILogger<DemoResetService> logger) : BackgroundService
    {
        public static readonly TimeOnly RunAt = new(3, 0);

        private readonly TimeZoneInfo _zone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);

        // Seed (comptes, postes, candidatures démo) puis catalogue, inscriptions, notes et factures démo
        public static DemoResetReport? RunOnce(IServiceProvider services)
        {
            using (var scope = services.CreateScope())
                scope.ServiceProvider.GetRequiredService<Seed>().SeedDataContext();

            // Un second contexte : celui du seed garde en mémoire des entités que la remise à zéro supprime
            using (var scope = services.CreateScope())
                return scope.ServiceProvider.GetRequiredService<DemoData>().Reset();
        }

        // Temps jusqu'au prochain passage ; 3 h existe tous les jours à Toronto (les changements d'heure se font à 2 h)
        public static TimeSpan DelayUntilNextRun(DateTimeOffset now, TimeZoneInfo zone)
        {
            var local = TimeZoneInfo.ConvertTime(now, zone).DateTime;
            var next = local.Date + RunAt.ToTimeSpan();
            if (next <= local) next = next.AddDays(1);
            return TimeZoneInfo.ConvertTimeToUtc(next, zone) - now.UtcDateTime;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(DelayUntilNextRun(clock.GetUtcNow(), _zone), clock, stoppingToken);

                // Une erreur ne doit pas arrêter l'API : on la note et on réessaiera la nuit suivante
                try
                {
                    logger.LogInformation("{Report}", RunOnce(services)?.ToString() ?? "Démo absente : rien à remettre à zéro.");
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Remise à zéro de la démo impossible.");
                }
            }
        }
    }
}
