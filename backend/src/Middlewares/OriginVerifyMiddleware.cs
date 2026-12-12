using System.Security.Cryptography;
using System.Text;

namespace MyUAAcademiaB.Middlewares
{
    // Sur AWS, seule notre distribution CloudFront doit joindre l'API : elle ajoute un en-tête secret à chaque requête.
    // La liste de préfixes CloudFront du groupe de sécurité laisse passer toutes les distributions CloudFront,
    // y compris celle d'un tiers pointée vers notre instance : ce secret les distingue.
    // Sans OriginVerify__Secret (Render, développement, tests), le middleware ne fait rien.
    public class OriginVerifyMiddleware(RequestDelegate next, IConfiguration config)
    {
        public const string Header = "X-Origin-Verify";
        public const string SecretKey = "OriginVerify:Secret";

        private readonly byte[]? _secret = string.IsNullOrEmpty(config[SecretKey]) ? null : Encoding.UTF8.GetBytes(config[SecretKey]!);

        public async Task InvokeAsync(HttpContext context)
        {
            if (_secret == null || Matches(context.Request.Headers[Header].ToString(), _secret))
            {
                await next(context);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { success = false, message = "Accès direct à l'API refusé." });
        }

        // Temps constant : la durée de la comparaison ne révèle pas combien de caractères sont justes
        private static bool Matches(string provided, byte[] secret) =>
            provided.Length > 0 && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(provided), secret);
    }
}
