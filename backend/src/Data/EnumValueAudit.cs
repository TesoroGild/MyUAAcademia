using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace MyUAAcademiaB.Data
{
    // Les enums sont stockés en texte : une valeur qui ne correspond plus à aucun membre (ancien nom, faute de frappe,
    // migration qui renomme sans convertir) fait planter toute lecture de la table (incident AWS du 2026-12-13 :
    // « Canadien » dans legal_status). Cet audit liste ces valeurs, colonne par colonne, sans charger les entités.
    public static class EnumValueAudit
    {
        public record Unreadable(string Table, string Column, string Value, string EnumType);

        public static async Task<List<Unreadable>> FindAsync(DataContext db)
        {
            var found = new List<Unreadable>();
            var connection = db.Database.GetDbConnection();
            await db.Database.OpenConnectionAsync();
            try
            {
                foreach (var entity in db.Model.GetEntityTypes())
                {
                    var table = entity.GetTableName();
                    if (table == null) continue;
                    var store = StoreObjectIdentifier.Table(table, entity.GetSchema());

                    foreach (var property in entity.GetProperties())
                    {
                        var enumType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                        var column = property.GetColumnName(store);
                        if (!enumType.IsEnum || column == null) continue;

                        await using var command = connection.CreateCommand();
                        command.CommandText = $"SELECT DISTINCT \"{column}\"::text FROM \"{table}\" WHERE \"{column}\" IS NOT NULL";
                        await using var reader = await command.ExecuteReaderAsync();
                        while (await reader.ReadAsync())
                        {
                            var value = reader.GetString(0);
                            if (!Enum.TryParse(enumType, value, ignoreCase: false, out _))
                                found.Add(new Unreadable(table, column, value, enumType.Name));
                        }
                    }
                }
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
            return found;
        }

        // Message pour les logs du démarrage ; null si tout se lit
        public static string? Describe(IReadOnlyCollection<Unreadable> found) =>
            found.Count == 0
                ? null
                : "Valeurs d'enum illisibles en base, les lectures de ces tables échoueront (500) : "
                  + string.Join(" ; ", found.Select(u => $"{u.Table}.{u.Column} = « {u.Value} » ({u.EnumType})"))
                  + ". Convertir ces valeurs par une migration.";
    }
}
