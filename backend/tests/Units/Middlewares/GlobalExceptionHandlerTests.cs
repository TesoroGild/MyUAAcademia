using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using MyUAAcademiaB.Middlewares;
using System.Text.Json;

namespace units.Middlewares
{
    public class GlobalExceptionHandlerTests
    {
        // Erreur imprévue : 500 au format commun, sans aucun détail technique dans la réponse
        [Fact]
        public async Task UnexpectedException_Returns500_InTheCommonFormat_WithoutDetails()
        {
            var ctx = new DefaultHttpContext();
            ctx.Response.Body = new MemoryStream();

            var handled = await new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance)
                .TryHandleAsync(ctx, new InvalidOperationException("connexion Npgsql perdue"), CancellationToken.None);

            handled.Should().BeTrue();
            ctx.Response.StatusCode.Should().Be(500);
            ctx.Response.Body.Position = 0;
            var body = await new StreamReader(ctx.Response.Body).ReadToEndAsync();
            var json = JsonDocument.Parse(body).RootElement;
            json.GetProperty("success").GetBoolean().Should().BeFalse();
            json.GetProperty("message").GetString().Should().Be("Une erreur inattendue est survenue. Réessayez plus tard.");
            body.Should().NotContain("Npgsql");
        }
    }
}
