import { test, expect } from "@playwright/test";
import { loginAsE2EAdmin, requireEnv } from "./helpers/api.js";

// Compte admin RÉEL (non démo) créé au démarrage de l'API par le seed E2E ; son mot de passe vient d'un secret.
test.describe("Admin réel du seed E2E (vraie API, vraie base)", () => {
  test("se connecte par l'interface avec son code et son mot de passe", async ({ page }) => {
    await page.goto("/login/employee");
    await page.locator("#code").fill("E2E-ADM-001");
    await page.locator("#pwd").fill(requireEnv("E2E_ADMIN_PASSWORD"));

    const reponse = page.waitForResponse((r) => r.url().includes("/Auth/login") && r.request().method() === "POST");
    await page.locator('button[type="submit"]').click();
    expect((await reponse).status()).toBe(200);

    await expect(page).toHaveURL(/\/adminspace/);
  });

  test("l'API accepte son cookie de session sur une route réservée au personnel", async () => {
    const admin = await loginAsE2EAdmin();
    const reponse = await admin.get("Auth/reconnect");
    expect(reponse.status()).toBe(200);
    await admin.dispose();
  });
});
