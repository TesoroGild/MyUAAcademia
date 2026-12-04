using MyUAAcademiaB.Enums;
using System.Security.Claims;

namespace MyUAAcademiaB.Helper
{
    public static class ClaimsPrincipalExtensions
    {
        public static bool IsStudentAccessingOther(this ClaimsPrincipal user, string permanentCode) =>
            user.IsInRole(nameof(UserRole.Student)) &&
            !string.Equals(user.FindFirstValue(ClaimTypes.NameIdentifier), permanentCode,
                           StringComparison.OrdinalIgnoreCase);

        public static bool IsStaff(this ClaimsPrincipal user) =>
            user.IsInRole(nameof(UserRole.Admin))
            || user.IsInRole(nameof(UserRole.Director))
            || user.IsInRole(nameof(UserRole.Secretary));
    }
}
