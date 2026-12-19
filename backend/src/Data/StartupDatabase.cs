using Microsoft.EntityFrameworkCore;

namespace MyUAAcademiaB.Data
{
    // Ce que l'API fait de la base au démarrage.
    // - Testing : rien (chaque test prépare sa base), sauf Database:MigrateOnStartup=true (CI full-stack).
    // - Ailleurs : migrations, seed et démo. Database:MigrateOnStartup=false quand le pipeline applique les
    //   migrations avant le déploiement (Render) : le seed et la démo tournent toujours, les migrations non.
    public static class StartupDatabase
    {
        public record Plan(bool Prepare, bool Migrate);

        public static Plan For(bool isTesting, bool? migrateOnStartup) =>
            isTesting
                ? new(migrateOnStartup == true, migrateOnStartup == true)
                : new(true, migrateOnStartup ?? true);

        // Sans migrations au démarrage, un schéma en retard ferait planter les requêtes une à une :
        // mieux vaut que l'API refuse de démarrer (Render garde alors l'ancienne version en ligne).
        public static string? PendingMigrationsProblem(DataContext db)
        {
            var pending = db.Database.GetPendingMigrations().ToList();
            return pending.Count == 0
                ? null
                : $"Migrations non appliquées : {string.Join(", ", pending)}. Le pipeline devait les appliquer avant "
                  + "le déploiement (Database__MigrateOnStartup=false) : l'API ne démarre pas sur un schéma en retard.";
        }
    }
}
