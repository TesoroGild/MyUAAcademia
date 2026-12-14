using Microsoft.AspNetCore.Diagnostics;
using MyUAAcademiaB.Dto;

namespace MyUAAcademiaB.Middlewares
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            // Détail technique dans les logs seulement, jamais dans la réponse
            _logger.LogError(exception, "Une exception non gérée s'est produite : {Message}", exception.Message);

            // Même format que toutes les autres erreurs de l'API
            httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await httpContext.Response.WriteAsJsonAsync(
                new ApiError("Une erreur inattendue est survenue. Réessayez plus tard."), cancellationToken);

            return true;
        }
    }
}
