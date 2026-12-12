using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MyUAAcademiaB.Helper;
using System.Net;

namespace units.Helper
{
    // L'IP retenue sert à la limitation par IP : elle ne doit jamais venir d'un X-Forwarded-For écrit par le visiteur
    public class ProxyHeadersTests
    {
        private const string Client = "203.0.113.7";
        private const string CloudFront = "130.176.0.1";

        private static async Task<(string? Ip, string Scheme)> Resolve(ForwardedHeadersOptions options, string forwardedFor)
        {
            var ctx = new DefaultHttpContext();
            ctx.Connection.RemoteIpAddress = IPAddress.Parse("10.0.0.5");   // le proxy, vu depuis l'API
            ctx.Request.Scheme = "http";
            ctx.Request.Headers["X-Forwarded-For"] = forwardedFor;
            ctx.Request.Headers["X-Forwarded-Proto"] = "https";

            await new ForwardedHeadersMiddleware(_ => Task.CompletedTask, NullLoggerFactory.Instance, Options.Create(options)).Invoke(ctx);

            return (ctx.Connection.RemoteIpAddress?.ToString(), ctx.Request.Scheme);
        }

        // Render : un proxy, qui ajoute l'IP du visiteur à droite de ce que le visiteur a envoyé
        [Fact]
        public async Task OneProxy_SpoofedValuesNeverChangeTheIp()
        {
            var options = ProxyHeaders.Options(forwardLimit: 1);

            for (var i = 1; i <= 15; i++)
            {
                var (ip, scheme) = await Resolve(options, $"198.51.100.{i}, {Client}");

                ip.Should().Be(Client);
                scheme.Should().Be("https");
            }
        }

        // AWS : CloudFront ajoute le visiteur, puis nginx ajoute CloudFront
        [Fact]
        public async Task TwoProxies_KeepsTheVisitor_NotCloudFront_NorTheSpoofedValue()
        {
            var (ip, _) = await Resolve(ProxyHeaders.Options(forwardLimit: 2), $"6.6.6.6, {Client}, {CloudFront}");

            ip.Should().Be(Client);
        }

        [Theory]
        [InlineData(null, 1)]
        [InlineData("2", 2)]
        [InlineData("0", 1)]    // jamais moins d'un proxy
        public void Options_ReadsTheLimitFromConfiguration(string? value, int expected)
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { [ProxyHeaders.ForwardLimitKey] = value })
                .Build();

            ProxyHeaders.Options(config).ForwardLimit.Should().Be(expected);
        }

        // Relais Vercel : l'IP du visiteur arrive dans un en-tête posé par Vercel
        private const string VercelHeader = "X-MyUA-Client-IP";

        private static HttpContext Request(string? headerValue)
        {
            var ctx = new DefaultHttpContext();
            ctx.Connection.RemoteIpAddress = IPAddress.Parse("10.193.32.5");   // proxy interne de Render
            if (headerValue != null) ctx.Request.Headers[VercelHeader] = headerValue;
            return ctx;
        }

        [Fact]
        public void ClientIp_ReadsTheVisitorFromTheTrustedHeader()
        {
            ProxyHeaders.ClientIp(Request(Client), VercelHeader).Should().Be(Client);
        }

        [Theory]
        [InlineData(null)]                         // en-tête absent
        [InlineData("pas-une-ip")]
        [InlineData("203.0.113.7, 198.51.100.7")]  // plusieurs valeurs : refusé
        public void ClientIp_MissingOrInvalidHeader_FallsBackToTheConnectionIp(string? headerValue)
        {
            ProxyHeaders.ClientIp(Request(headerValue), VercelHeader).Should().Be("10.193.32.5");
        }

        [Fact]
        public void ClientIp_NoTrustedHeader_IgnoresAnyValueSent()
        {
            ProxyHeaders.ClientIp(Request("198.51.100.7"), trustedHeader: null).Should().Be("10.193.32.5");
        }

        [Theory]
        [InlineData("X-MyUA-Client-IP", "secret", "X-MyUA-Client-IP")]
        [InlineData("X-MyUA-Client-IP", null, null)]   // sans X-Origin-Verify, n'importe qui pourrait poser l'en-tête
        [InlineData(null, "secret", null)]
        public void TrustedClientIpHeader_OnlyWhenTheOriginIsVerified(string? header, string? secret, string? expected)
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                [ProxyHeaders.ClientIpHeaderKey] = header,
                ["OriginVerify:Secret"] = secret
            }).Build();

            ProxyHeaders.TrustedClientIpHeader(config).Should().Be(expected);
        }
    }
}
