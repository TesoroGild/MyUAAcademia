using FluentAssertions;
using integrations.Helpers;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;

namespace integrations
{
    // En-têtes de sécurité envoyés par l'API elle-même : la version Vercel appelle Render sans CloudFront.
    // Hôte hors « localhost », que HSTS exclut par défaut.
    public class SecurityHeadersTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public SecurityHeadersTests(CustomWebApplicationFactory factory) =>
            _client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("http://api.myua.test") });

        // Route protégée appelée sans session : la réponse s'arrête à l'authentification, sans base de données
        private Task<HttpResponseMessage> Get(bool behindHttpsProxy)
        {
            var req = new HttpRequestMessage(HttpMethod.Get, "/api/Auth/demo-stats");
            if (behindHttpsProxy)
            {
                req.Headers.Add("X-Forwarded-For", "203.0.113.7");
                req.Headers.Add("X-Forwarded-Proto", "https");
            }
            return _client.SendAsync(req);
        }

        [Fact]
        public async Task EveryResponse_HasNosniff_EvenARefusal()
        {
            var response = await Get(behindHttpsProxy: false);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            response.Headers.GetValues("X-Content-Type-Options").Should().ContainSingle("nosniff");
        }

        // Le relais Vercel met en cache les réponses selon leurs en-têtes : aucune réponse de l'API ne doit être gardée
        [Fact]
        public async Task EveryResponse_IsNeverStored_EvenARefusal()
        {
            var response = await Get(behindHttpsProxy: false);

            response.Headers.CacheControl!.NoStore.Should().BeTrue();
        }

        // Le proxy (Render, Elastic Beanstalk) termine le HTTPS : seul X-Forwarded-Proto dit que le visiteur est en HTTPS
        [Fact]
        public async Task BehindAnHttpsProxy_SendsHstsForOneYear()
        {
            var response = await Get(behindHttpsProxy: true);

            response.Headers.GetValues("Strict-Transport-Security").Should().ContainSingle("max-age=31536000");
        }

        [Fact]
        public async Task PlainHttp_SendsNoHsts()
        {
            var response = await Get(behindHttpsProxy: false);

            response.Headers.Contains("Strict-Transport-Security").Should().BeFalse();
        }
    }
}
