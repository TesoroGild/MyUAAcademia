using FluentAssertions;
using integrations.Helpers;
using Microsoft.AspNetCore.Hosting;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace integrations
{
    // Sur AWS, l'API refuse toute requête qui ne vient pas de notre distribution CloudFront (en-tête secret)
    public class OriginVerifyTests : IClassFixture<CustomWebApplicationFactory>
    {
        private const string Secret = "secret-de-test-0123456789";
        private readonly CustomWebApplicationFactory _factory;

        public OriginVerifyTests(CustomWebApplicationFactory factory) => _factory = factory;

        private HttpClient Client(string? secret) => secret == null
            ? _factory.CreateClient()
            : _factory.WithWebHostBuilder(b => b.UseSetting("OriginVerify:Secret", secret)).CreateClient();

        // Route protégée sans session : si l'en-tête passe, la réponse est le 401 de l'authentification
        private static Task<HttpResponseMessage> Get(HttpClient client, string? header)
        {
            var req = new HttpRequestMessage(HttpMethod.Get, "/api/Auth/demo-stats");
            if (header != null) req.Headers.Add("X-Origin-Verify", header);
            return client.SendAsync(req);
        }

        [Fact]
        public async Task NoSecretConfigured_LetsEverythingThrough()
        {
            var response = await Get(Client(null), header: null);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task RightHeader_PassesThrough()
        {
            var response = await Get(Client(Secret), Secret);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Theory]
        [InlineData(null)]                              // appel direct, sans CloudFront
        [InlineData("secret-de-test-0123456788")]       // même longueur, dernier caractère faux
        [InlineData("court")]                           // longueur différente
        public async Task MissingOrWrongHeader_Returns403(string? header)
        {
            var response = await Get(Client(Secret), header);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();   // accents échappés dans le JSON brut
            body.GetProperty("success").GetBoolean().Should().BeFalse();
            body.GetProperty("message").GetString().Should().Be("Accès direct à l'API refusé.");
            response.Headers.GetValues("X-Content-Type-Options").Should().ContainSingle("nosniff");
        }
    }
}
