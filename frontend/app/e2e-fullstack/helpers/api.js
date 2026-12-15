import { request } from "@playwright/test";

// Même adresse que celle utilisée par le front pendant le test (variable du job CI)
const API_URL = (process.env.VITE_API_URL ?? "http://localhost:8080/api").replace(/\/?$/, "/");

/** Valeur d'une variable d'environnement obligatoire : le test échoue avec un message clair si elle manque. */
export function requireEnv(name) {
  const value = process.env[name];
  if (!value) throw new Error(`Variable d'environnement ${name} manquante (secret GitHub en CI, export en local).`);
  return value;
}

/** Suffixe unique, pour que chaque exécution crée ses propres données sans dépendre des autres tests. */
export function uniqueSuffix() {
  return `${Date.now().toString(36)}${Math.random().toString(36).slice(2, 6)}`.toUpperCase();
}

/**
 * Se connecte à la vraie API et renvoie un client HTTP authentifié (vrai cookie SESSION_ID).
 * Le cookie est marqué « Secure » alors que la CI parle en HTTP : on le renvoie donc nous-mêmes dans l'en-tête Cookie,
 * ce qui ne dépend pas de la façon dont Playwright traite les cookies Secure sur localhost.
 * @param {string} path  « Auth/login » (employé avec code et mot de passe) ou « Auth/demo-login »
 * @param {object} body  corps JSON de la requête
 */
export async function loginApi(path, body) {
  const anonymous = await request.newContext({ baseURL: API_URL });
  const response = await anonymous.post(path, { data: body });
  if (!response.ok()) {
    const text = await response.text();
    await anonymous.dispose();
    throw new Error(`${path} a répondu ${response.status()} : ${text}`);
  }
  const sessionCookie = response
    .headersArray()
    .filter((h) => h.name.toLowerCase() === "set-cookie")
    .map((h) => h.value.split(";")[0])
    .find((c) => c.startsWith("SESSION_ID="));
  await anonymous.dispose();
  if (!sessionCookie) throw new Error(`${path} n'a pas posé de cookie SESSION_ID.`);

  return request.newContext({ baseURL: API_URL, extraHTTPHeaders: { Cookie: sessionCookie } });
}

/** Client authentifié du compte admin réel créé par le seed E2E (Testing seulement). */
export const loginAsE2EAdmin = () =>
  loginApi("Auth/login", { code: "E2E-ADM-001", pwd: requireEnv("E2E_ADMIN_PASSWORD") });

/** Client authentifié d'un compte démo du seed (rôle : admin, director, secretary, professor, student). */
export const loginAsDemo = (role, account = 1) => loginApi("Auth/demo-login", { role, account });
