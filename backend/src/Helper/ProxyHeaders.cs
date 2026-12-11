using Microsoft.AspNetCore.HttpOverrides;

namespace MyUAAcademiaB.Helper
{
    // Confiance dans les en-têtes X-Forwarded-* du ou des proxys placés devant l'API.
    // ASP.NET lit X-Forwarded-For depuis la droite et s'arrête après ForwardLimit entrées : seules celles ajoutées
    // par nos proxys sont lues, jamais une valeur envoyée par le visiteur. La limite doit donc égaler le nombre de proxys :
    // trop petite, l'IP retenue est celle d'un proxy (limitation partagée) ; trop grande, le visiteur peut choisir son IP.
    public static class ProxyHeaders
    {
        public const string ForwardLimitKey = "ForwardedHeaders:ForwardLimit";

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
