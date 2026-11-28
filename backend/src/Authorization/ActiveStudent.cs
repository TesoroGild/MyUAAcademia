using Microsoft.AspNetCore.Authorization;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using System.Security.Claims;

namespace MyUAAcademiaB.Authorization
{
    public class ActiveStudentRequirement : IAuthorizationRequirement { }

    public class ActiveStudentHandler(IUserProgramService service) : AuthorizationHandler<ActiveStudentRequirement>
    {
        protected override Task HandleRequirementAsync(
            AuthorizationHandlerContext context, ActiveStudentRequirement requirement)
        {
            // Le personnel passe : c'est l'attribut Roles qui décide déjà qui a le droit
            if (!context.User.IsInRole(nameof(UserRole.Student)))
            {
                context.Succeed(requirement);
                return Task.CompletedTask;
            }

            var code = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (code != null && service.GetPhaseInfo(code).Phase == StudentPhase.Active)
                context.Succeed(requirement);

            return Task.CompletedTask;
        }
    }
}
