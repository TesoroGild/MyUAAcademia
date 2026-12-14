using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization.Policy;
using MyUAAcademiaB.Authorization;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using System.Security.Claims;
using System.Text.Json;

namespace MyUAAcademiaB.Middlewares
{
    public class ForbiddenCodeResultHandler : IAuthorizationMiddlewareResultHandler
    {
        private readonly AuthorizationMiddlewareResultHandler _default = new();

        public const string SessionRequiredMessage = "Session absente ou expirée. Connectez-vous.";

        public async Task HandleAsync(RequestDelegate next, HttpContext context,
            AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
        {
            // Sans session : 401 au format commun (le corps était vide)
            if (authorizeResult.Challenged)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new ApiError(SessionRequiredMessage));
                return;
            }

            if (!authorizeResult.Forbidden)
            {
                await _default.HandleAsync(next, context, policy, authorizeResult);   // 401, succès...
                return;
            }

            var failed = authorizeResult.AuthorizationFailure?.FailedRequirements.ToList() ?? [];
            string? code = null, message = null, phase = null;

            // Ordre voulu : un étudiant qui appelle un endpoint admin reçoit FORBIDDEN_ROLE, pas PHASE_NOT_ACTIVE
            if (failed.OfType<RolesAuthorizationRequirement>().Any())
            {
                code = ForbiddenCodes.ForbiddenRole;
                message = "Action non autorisée pour votre rôle.";
            }
            else if (failed.OfType<ActiveStudentRequirement>().Any())
            {
                code = ForbiddenCodes.PhaseNotActive;
                message = "Votre inscription n'est pas active.";
                var userCode = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (userCode != null)
                {
                    var info = context.RequestServices.GetRequiredService<IUserProgramService>().GetPhaseInfo(userCode);
                    phase = JsonNamingPolicy.CamelCase.ConvertName(info.Phase.ToString());   // même format que le login
                }
            }
            else if (failed.OfType<NotDemoRequirement>().Any())
            {
                code = ForbiddenCodes.DemoAccount;
                message = "Action non disponible avec un compte de démonstration.";
            }

            if (code == null)
            {
                await _default.HandleAsync(next, context, policy, authorizeResult);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { success = false, code, message, phase });
        }
    }
}
