// Routing Middleware Vercel : relaie les appels /api/* vers l'API sur Render, et seulement eux.
// Tout le relais est fait ici. Un bloc `routes` dans vercel.json passe avant le middleware : sa règle vers
// Render terminait la requête, et ce middleware ne s'exécutait jamais sur /api.
//
// Derrière le relais, X-Forwarded-For commence par ce que le visiteur a envoyé : l'API ne peut pas s'y fier
// pour la limitation par IP. Vercel, lui, connaît la vraie IP : on la transmet dans un en-tête à nous.
// Render n'accepte que les requêtes portant le secret X-Origin-Verify, donc ces en-têtes ne peuvent pas
// être forgés en contournant Vercel.
import { ipAddress, rewrite } from "@vercel/functions";

export const API_ORIGIN = "https://myuaacademia.onrender.com";
export const CLIENT_IP_HEADER = "X-MyUA-Client-IP";
export const ORIGIN_VERIFY_HEADER = "X-Origin-Verify";

export const config = {
  matcher: "/api/:path*",
};

export default function middleware(request) {
  const { pathname, search } = new URL(request.url);
  const headers = new Headers(request.headers);

  // Jamais la valeur du navigateur pour ces deux en-têtes : on la retire avant de poser la nôtre
  headers.delete(CLIENT_IP_HEADER);
  headers.delete(ORIGIN_VERIFY_HEADER);

  // Le Host reçu est le domaine Vercel ; Render doit recevoir le sien, déduit de la destination
  headers.delete("host");

  const ip = ipAddress(request);
  if (ip) headers.set(CLIENT_IP_HEADER, ip);

  // Même valeur que OriginVerify__Secret sur Render ; lue à l'exécution (variable Vercel « Sensitive »)
  const secret = process.env.ORIGIN_VERIFY_SECRET;
  if (secret) headers.set(ORIGIN_VERIFY_HEADER, secret);

  // `request.headers` : en-têtes envoyés à Render, pas ceux de la réponse
  return rewrite(new URL(pathname + search, API_ORIGIN), { request: { headers } });
}
