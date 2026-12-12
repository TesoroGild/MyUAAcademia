using Microsoft.AspNetCore.HttpOverrides;
using System.Net;

namespace MyUAAcademiaB.Helper
{
    // Confiance dans les en-têtes X-Forwarded-* du ou des proxys placés devant l'API.
    // ASP.NET lit X-Forwarded-For depuis la droite et s'arrête après ForwardLimit entrées : seules celles ajoutées
    // par nos proxys sont lues, jamais une valeur envoyée par le visiteur. La limite doit donc égaler le nombre de proxys :
    // trop petite, l'IP retenue est celle d'un proxy (limitation partagée) ; trop grande, le visiteur peut choisir son IP.
    public static class ProxyHeaders
    {
        public const string ForwardLimitKey = "ForwardedHeaders:ForwardLimit";
        public const string ClientIpHeaderKey = "ClientIp:Header";

        // Derrière le relais Vercel, X-Forwarded-For ne désigne pas le visiteur : Vercel y reprend la valeur envoyée
        // par le visiteur, et les adresses suivantes (sorties Vercel, Cloudflare, Render) changent ou sont partagées.
        // Vercel pose donc lui-même l'IP du visiteur dans un en-tête à nous, en écrasant toute valeur reçue.
        // Ce n'est sûr que si l'origine n'accepte que Vercel : l'en-tête est ignoré sans OriginVerify:Secret.
        public static string? TrustedClientIpHeader(IConfiguration config)
        {
            var header = config[ClientIpHeaderKey];
            return string.IsNullOrWhiteSpace(header) || string.IsNullOrEmpty(config["OriginVerify:Secret"]) ? null : header;
        }

        // IP utilisée par la limitation : l'en-tête de confiance s'il contient une IP valide, sinon l'IP de connexion
        public static string ClientIp(HttpContext context, string? trustedHeader)
        {
            if (trustedHeader != null && IPAddress.TryParse(context.Request.Headers[trustedHeader].ToString().Trim(), out var ip))
                return ip.ToString();

            return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        }

        // 1 par défaut (Render) ; 2 sur AWS (CloudFront puis nginx d'Elastic Beanstalk)
        public static ForwardedHeadersOptions Options(IConfiguration config) =>
            Options(Math.Max(1, config.GetValue(ForwardLimitKey, 1)));

        public static ForwardedHeadersOptions Options(int forwardLimit)
        {
            var options = new ForwardedHeadersOptions
            {
                ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
                ForwardLimit = forwardLimit
            };
            // Par défaut, seul 127.0.0.1 est cru : derrière Render ou Elastic Beanstalk, le proxy arrive d'une IP interne
            options.KnownNetworks.Clear();
            options.KnownProxies.Clear();
            return options;
        }
    }
}
