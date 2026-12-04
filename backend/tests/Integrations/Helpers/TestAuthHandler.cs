using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace integrations.Helpers
{
    public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "TestScheme";
        public const string RoleHeader = "X-Test-Role";
        public const string CodeHeader = "X-Test-Code";
        public const string DemoHeader = "X-Test-Demo";

        public TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(RoleHeader, out var role))
                return Task.FromResult(AuthenticateResult.NoResult());

            var code = Request.Headers.TryGetValue(CodeHeader, out var c) ? c.ToString() : "TEST-001";

            var claims = new List<Claim>
            {
                new(ClaimTypes.Role, role.ToString()),
                new(ClaimTypes.NameIdentifier, code)
            };

            if (Request.Headers.TryGetValue(DemoHeader, out var demo) && demo == "true")
                claims.Add(new Claim("isDemo", "true"));

            var identity = new ClaimsIdentity(claims, SchemeName);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }

    }
}
