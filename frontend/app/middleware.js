// Routing Middleware Vercel : ne s'exécute que sur les appels à l'API relayés vers Render (vercel.json).
// Derrière le relais, X-Forwarded-For commence par ce que le visiteur a envoyé : l'API ne peut pas
// s'y fier pour la limitation par IP. Vercel, lui, connaît la vraie IP : on la transmet dans un en-tête
// à nous, en écrasant toute valeur venue du navigateur. Render n'accepte que les requêtes de Vercel
// (X-Origin-Verify), donc cet en-tête ne peut pas être forgé.
import { ipAddress, next } from "@vercel/functions";

export const CLIENT_IP_HEADER = "X-MyUA-Client-IP";

export const config = {
  matcher: "/api/:path*",
};

export default function middleware(request) {
  const headers = new Headers(request.headers);
  headers.delete(CLIENT_IP_HEADER); // jamais la valeur du navigateur

  const ip = ipAddress(request);
  if (ip) headers.set(CLIENT_IP_HEADER, ip);

  // `request.headers` : en-têtes transmis à la suite (le relais vers Render), pas à la réponse
  return next({ request: { headers } });
}
