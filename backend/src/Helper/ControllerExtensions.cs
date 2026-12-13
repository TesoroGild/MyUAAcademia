using Microsoft.AspNetCore.Mvc;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;
using System.Security.Claims;

namespace MyUAAcademiaB.Helper
{
    public static class ControllerExtensions
    {
        // Toutes les erreurs passent par ici : un seul format, { success: false, code?, message, errors? } (voir ApiError)
        public static IActionResult Error(this ControllerBase c, int status, string message, string? code = null, object? errors = null) =>
            c.StatusCode(status, new ApiError(message, code, errors));

        // 400 : la requête elle-même est invalide (donnée absente, mal formée, sans sens dans ce contexte)
        public static IActionResult BadRequestError(this ControllerBase c, string message, string? code = null, object? errors = null) =>
            c.Error(StatusCodes.Status400BadRequest, message, code, errors);

        // 401 : pas de session valide
        public static IActionResult UnauthorizedError(this ControllerBase c, string message, string? code = null) =>
            c.Error(StatusCodes.Status401Unauthorized, message, code);

        // 403 : session valide, action interdite ; code toujours présent (FORBIDDEN_ROLE, NOT_OWNER, DEMO_ACCOUNT…)
        public static IActionResult Forbidden(this ControllerBase c, string code, string message) =>
            c.Error(StatusCodes.Status403Forbidden, message, code);

        // 404 : la requête est correcte mais vise un élément introuvable
        public static IActionResult NotFoundError(this ControllerBase c, string message, string? code = null, object? errors = null) =>
            c.Error(StatusCodes.Status404NotFound, message, code, errors);

        // 409 : conflit avec l'existant (existe déjà, créneau pris…)
        public static IActionResult ConflictError(this ControllerBase c, string message, string? code = null, object? errors = null) =>
            c.Error(StatusCodes.Status409Conflict, message, code, errors);

        // Échec métier prévu (ReviewResult des services) → code HTTP et format commun ; le code métier suit quand il existe
        public static IActionResult FromFailure(this ControllerBase c, ReviewResult r) => r.Outcome switch
        {
            ReviewOutcome.NotFound => c.NotFoundError(r.Message!, r.Code),
            ReviewOutcome.Conflict => c.ConflictError(r.Message!, r.Code),
            ReviewOutcome.Forbidden => c.Forbidden(r.Code!, r.Message!),
            ReviewOutcome.BadRequest => c.BadRequestError(r.Message!, r.Code),
            _ => throw new InvalidOperationException($"FromFailure appelé avec un résultat {r.Outcome}.")
        };

        // Action réussie sans données à renvoyer : 200 { success: true, message }
        public static IActionResult Done(this ControllerBase c, string message) => c.Ok(new ApiDone(message));

        // Message d'un lot refusé : nomme les premiers éléments en cause, le détail complet va dans errors
        public static string ListForMessage(IReadOnlyCollection<string> items, int shown = 5) =>
            items.Count <= shown
                ? string.Join(", ", items)
                : $"{string.Join(", ", items.Take(shown))} et {items.Count - shown} autre{(items.Count - shown > 1 ? "s" : "")}";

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
