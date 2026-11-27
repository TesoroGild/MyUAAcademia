using Microsoft.AspNetCore.Mvc;

namespace MyUAAcademiaB.Helper
{
    public static class ControllerExtensions
    {
        public static IActionResult Forbidden(this ControllerBase c, string code, string message) =>
            c.StatusCode(StatusCodes.Status403Forbidden, new { success = false, code, message });
    }
}
