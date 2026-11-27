using Microsoft.AspNetCore.Authorization;
using MyUAAcademiaB.Helper;

namespace MyUAAcademiaB.Authorization
{
    public class NotDemoRequirement : IAuthorizationRequirement { }

    public class NotDemoHandler : AuthorizationHandler<NotDemoRequirement>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext ctx, NotDemoRequirement req)
        {
            if (!ctx.User.HasClaim(ForbiddenCodes.DemoAccount, "true")) ctx.Succeed(req);
            return Task.CompletedTask;
        }
    }
}
