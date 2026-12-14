using FluentAssertions;
using integrations.Helpers;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace integrations
{
    // Les erreurs produites hors des contrôleurs ont aussi le format commun
    public class ErrorFormatTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public ErrorFormatTests(CustomWebApplicationFactory factory) => _client = factory.CreateClient();

        [Fact]
        public async Task NoSession_Returns401_WithAMessage()
        {
            var response = await _client.GetAsync("/api/Auth/demo-stats");

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("success").GetBoolean().Should().BeFalse();
            body.GetProperty("message").GetString().Should().Be("Session absente ou expirée. Connectez-vous.");
        }
    }
}
