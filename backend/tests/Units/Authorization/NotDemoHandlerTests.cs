using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using MyUAAcademiaB.Authorization;
using System.Security.Claims;

namespace units.Authorization
{
    public class NotDemoHandlerTests
    {
        private static AuthorizationHandlerContext Ctx(params Claim[] claims) =>
            new(new IAuthorizationRequirement[] { new NotDemoRequirement() },
                new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")), null);

        [Fact]
        public async Task DemoClaim_Fails()
        {
            var ctx = Ctx(new Claim("isDemo", "true"));
            await new NotDemoHandler().HandleAsync(ctx);
            ctx.HasSucceeded.Should().BeFalse();
        }

        [Fact]
        public async Task NoDemoClaim_Succeeds()
        {
            var ctx = Ctx(new Claim(ClaimTypes.Role, "Admin"));
            await new NotDemoHandler().HandleAsync(ctx);
            ctx.HasSucceeded.Should().BeTrue();
        }

        [Fact]
        public async Task DemoClaimSetToFalse_Succeeds()
        {
            var ctx = Ctx(new Claim("isDemo", "false"));
            await new NotDemoHandler().HandleAsync(ctx);
            ctx.HasSucceeded.Should().BeTrue();
        }
    }
}