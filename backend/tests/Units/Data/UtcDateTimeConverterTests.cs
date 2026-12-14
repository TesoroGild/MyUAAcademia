using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Models;

namespace units.Data
{
    // timestamptz n'accepte que l'UTC : toute date écrite doit l'être, quelle que soit sa provenance
    public class UtcDateTimeConverterTests
    {
        private static readonly UtcDateTimeConverter Converter = new();

        [Fact]
        public void DateWithoutTimeZone_IsReadAsUtc_SameClock()
        {
            var fromFront = new DateTime(2026, 10, 1);   // « 2026-10-01 » reçu en JSON : Kind Unspecified

            var stored = (DateTime)Converter.ConvertToProvider(fromFront)!;

            stored.Kind.Should().Be(DateTimeKind.Utc);
            stored.Ticks.Should().Be(fromFront.Ticks);
        }

        [Fact]
        public void LocalDate_IsConvertedToUtc()
        {
            var local = new DateTime(2026, 10, 1, 9, 0, 0, DateTimeKind.Local);

            ((DateTime)Converter.ConvertToProvider(local)!).Should().Be(local.ToUniversalTime());
        }

        [Fact]
        public void UtcDate_IsUnchanged_AndReadBackAsUtc()
        {
            var utc = new DateTime(2026, 10, 1, 13, 0, 0, DateTimeKind.Utc);

            ((DateTime)Converter.ConvertToProvider(utc)!).Should().Be(utc);
            ((DateTime)Converter.ConvertFromProvider(new DateTime(2026, 10, 1, 13, 0, 0))!).Kind.Should().Be(DateTimeKind.Utc);
        }

        // La règle vaut pour tout le modèle, y compris les dates facultatives
        [Theory]
        [InlineData(typeof(Bills), nameof(Bills.DeadLine))]
        [InlineData(typeof(Bills), nameof(Bills.DateOfPaiement))]
        [InlineData(typeof(UserProgramEnrollment), nameof(UserProgramEnrollment.EnrollmentDate))]
        [InlineData(typeof(StudentFiles), nameof(StudentFiles.UploadedAt))]
        public void EveryDateTimeProperty_UsesTheConverter(Type entity, string property)
        {
            using var ctx = new DataContext(new DbContextOptionsBuilder<DataContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

            ctx.Model.FindEntityType(entity)!.FindProperty(property)!.GetValueConverter()
                .Should().BeOfType<UtcDateTimeConverter>();
        }
    }
}
