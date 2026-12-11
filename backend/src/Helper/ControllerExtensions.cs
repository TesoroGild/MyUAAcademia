using Microsoft.AspNetCore.Mvc;
using MyUAAcademiaB.Enums;
using System.Security.Claims;

namespace MyUAAcademiaB.Helper
{
    public static class ControllerExtensions
    {
        public static IActionResult Forbidden(this ControllerBase c, string code, string message) =>
            c.StatusCode(StatusCodes.Status403Forbidden, new { success = false, code, message });

        public const string DemoScopeMessage = "Un compte de démonstration ne peut traiter que les dossiers de démonstration.";

        public static bool IsDemo(this ControllerBase c) => c.User.HasClaim(ForbiddenCodes.DemoClaim, "true");

        public static IActionResult DemoScopeForbidden(this ControllerBase c) =>
            c.Forbidden(ForbiddenCodes.DemoAccount, DemoScopeMessage);

        public static bool IsOwnerOrStaff(this ControllerBase controller, string permanentCode) =>
            !controller.User.IsInRole(nameof(UserRole.Student))
            || string.Equals(controller.User.FindFirstValue(ClaimTypes.NameIdentifier),
                             permanentCode, StringComparison.OrdinalIgnoreCase);
    }
}
