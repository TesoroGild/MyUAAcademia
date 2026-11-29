using Microsoft.AspNetCore.Mvc;
using MyUAAcademiaB.Enums;
using System.Security.Claims;

namespace MyUAAcademiaB.Helper
{
    public static class ControllerExtensions
    {
        public static IActionResult Forbidden(this ControllerBase c, string code, string message) =>
            c.StatusCode(StatusCodes.Status403Forbidden, new { success = false, code, message });

        public static bool IsOwnerOrStaff(this ControllerBase controller, string permanentCode) =>
            !controller.User.IsInRole(nameof(UserRole.Student))
            || string.Equals(controller.User.FindFirstValue(ClaimTypes.NameIdentifier),
                             permanentCode, StringComparison.OrdinalIgnoreCase);
    }
}
