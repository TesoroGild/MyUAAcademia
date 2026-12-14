using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace MyUAAcademiaB.Data
{
    // Les colonnes de date sont en timestamptz : Npgsql refuse d'y écrire un DateTime qui n'est pas en UTC (500).
    // Appliquée à tous les DateTime du modèle (DataContext.ConfigureConventions) :
    // - une date sans fuseau (ex. « 2026-10-01 » reçu du front) est lue comme UTC ;
    // - une date en heure locale est convertie en UTC ;
    // - une date relue depuis la base est toujours marquée UTC.
    // Les jours du calendrier sans heure sont des DateOnly et ne passent pas par ici.
    public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        v => ToUtc(v),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
    {
        public static DateTime ToUtc(DateTime value) => value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }
}
