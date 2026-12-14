import { expect } from "@playwright/test";

const API_URL = process.env.VITE_API_URL ?? "http://localhost:8080/api";

/**
 * Note les réponses de la vraie API qui signalent une panne (5xx) pendant le test.
 * Un 5xx veut dire : migration, seed ou code du back cassé. À vérifier avec expectNoApiFailures().
 * Les 401 ne comptent pas : sans session, la page de connexion en reçoit un légitimement (Auth/reconnect).
 */
export function watchApiFailures(page) {
  const failures = [];
  page.on("response", (response) => {
    const status = response.status();
    if (response.url().startsWith(API_URL) && status >= 500) {
      failures.push(`${status} ${response.request().method()} ${response.url()}`);
    }
  });
  return failures;
}

export const expectNoApiFailures = (failures) => expect(failures, "réponses d'erreur de l'API").toEqual([]);

/** Connexion démo par l'interface : le bouton du rôle, puis la vraie réponse de l'API. */
export async function demoLoginThroughUi(page, { loginPath, buttonName }) {
  await page.goto(loginPath);
  const reponse = page.waitForResponse((r) => r.url().includes("/Auth/demo-login") && r.request().method() === "POST");
  await page.getByRole("button", { name: buttonName }).click();
  expect((await reponse).status()).toBe(200);
}
