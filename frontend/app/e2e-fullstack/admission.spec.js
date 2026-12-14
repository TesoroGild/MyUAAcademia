import { test, expect } from "@playwright/test";
import { expectNoApiFailures, watchApiFailures } from "./helpers/page.js";
import { uniqueSuffix } from "./helpers/api.js";

const PASSWORD = "Secure123!";

// Même saisie que la suite mockée (déjà validée contre le vrai DOM), avec un courriel unique par exécution.
const fillAdmissionForm = async (page, email) => {
  await page.fill('input[name="lastname"]', "Testeur");
  await page.fill('input[name="firstname"]', "Reel");
  await page.selectOption('select[name="sexe"]', "F");

  // react-datepicker : on tape la date, Tab ferme le calendrier (voir e2e/admission.spec.js pour le détail)
  const birthDay = page.getByPlaceholder("jj/mm/aaaa");
  await birthDay.click();
  await birthDay.fill("15/06/1995");
  await birthDay.press("Tab");
  await expect(page.locator(".react-datepicker-popper")).toHaveCount(0);
  await expect(birthDay).toHaveValue("15/06/1995");

  await page.fill('input[name="nationality"]', "Japonaise");
  await page.fill('input[name="personalEmail"]', email);
  await page.locator('input[type="tel"]').fill("5145550123");
  await page.fill('input[name="streetAddress"]', "1234 rue des Tests, Montréal, QC");

  await page.getByPlaceholder("Au moins 10 caractères").fill(PASSWORD);
  await page.getByPlaceholder("Répétez votre mot de passe").fill(PASSWORD);
};

test.describe("Admission d'un nouvel étudiant (vraie API, vraie base)", () => {
  test("le compte créé existe en base : on s'y connecte avec le code permanent donné", async ({ page }) => {
    const failures = watchApiFailures(page);
    const email = `reel.${uniqueSuffix().toLowerCase()}@e2e.invalid`;

    await page.goto("/admission");
    await fillAdmissionForm(page, email);
    await page.getByRole("button", { name: /continuer/i }).click();
    await expect(page).toHaveURL(/\/admission\/verify/);

    // Sans programme : gratuit, pas d'étape de paiement. La vraie API crée l'étudiant.
    await expect(page.getByText("Frais de dossier : 0 $")).toBeVisible();
    const creation = page.waitForResponse((r) => r.url().includes("/User/student") && r.request().method() === "POST");
    await page.getByRole("button", { name: /créer mon compte/i }).click();
    expect((await creation).status()).toBe(200);
    await expect(page).toHaveURL(/\/admission\/bill/);
    await expect(page.getByText("Compte créé avec succès")).toBeVisible();

    // « Me connecter » pré-remplit le code permanent généré par la vraie API
    await page.getByRole("button", { name: /me connecter/i }).click();
    await expect(page).toHaveURL(/\/login\/user/);
    const permanentCode = await page.locator("#code").inputValue();
    expect(permanentCode).not.toBe("");

    // Connexion avec le mot de passe choisi : prouve que l'étudiant est enregistré et son mot de passe haché en base
    await page.fill("#pwd", PASSWORD);
    const login = page.waitForResponse((r) => r.url().includes("/Auth/login2") && r.request().method() === "POST");
    await page.locator('button[type="submit"]').click();
    expect((await login).status()).toBe(200);

    // Sans programme, la phase n'est pas « active » : le front peut ouvrir /applications au lieu de /studentspace
    await expect(page).toHaveURL(/\/(studentspace|applications)/);
    const cookies = await page.context().cookies();
    expect(cookies.map((c) => c.name)).toContain("SESSION_ID");

    expectNoApiFailures(failures);
  });
});
