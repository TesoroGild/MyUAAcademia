import { test, expect } from "@playwright/test";
import { loginAsE2EAdmin, uniqueSuffix } from "./helpers/api.js";
import { PASSWORD, fillAdmissionForm, selectProgram } from "./helpers/admission.js";
import { createProgram } from "./helpers/catalogue.js";
import { expectNoApiFailures, watchApiFailures } from "./helpers/page.js";

// Candidature complète sur la vraie pile. Le programme est créé par le vrai admin (appel authentifié à l'API),
// le reste suit le parcours d'un vrai étudiant ; la décision du personnel passe par la vraie API.
test.describe("Candidature, décision du personnel, réponse de l'étudiant (vraie API, vraie base)", () => {
  test("un nouvel étudiant postule, est admis, puis choisit de suivre le programme", async ({ page }) => {
    const failures = watchApiFailures(page);
    const suffix = uniqueSuffix();
    const admin = await loginAsE2EAdmin();
    const title = await createProgram(admin, suffix);

    // 1. Admission publique avec ce programme : compte créé, frais de dossier (simulés par le front) payés
    await page.goto("/admission");
    await fillAdmissionForm(page, `cand.${suffix.toLowerCase()}@e2e.invalid`);
    await selectProgram(page, title);
    await page.getByRole("button", { name: /continuer/i }).click();
    await expect(page).toHaveURL(/\/admission\/verify/);
    await expect(page.getByText("Frais de dossier : 120 $ (1 × 120 $)")).toBeVisible();

    const creation = page.waitForResponse((r) => r.url().includes("/User/student") && r.request().method() === "POST");
    await page.getByRole("button", { name: /confirmer et passer au paiement/i }).click();
    expect((await creation).status()).toBe(200);
    await expect(page).toHaveURL(/\/admission\/payment/);

    await page.getByText("Remplissage auto").click();
    await page.getByRole("button", { name: /payer/i }).click();
    await expect(page).toHaveURL(/\/admission\/bill/, { timeout: 15000 });

    // 2. Connexion avec le code permanent donné par l'API : la candidature est en attente
    await page.getByRole("button", { name: /me connecter/i }).click();
    await expect(page).toHaveURL(/\/login\/user/);
    const permanentCode = await page.locator("#code").inputValue();
    expect(permanentCode).not.toBe("");
    await page.fill("#pwd", PASSWORD);
    await page.locator('button[type="submit"]').click();
    await expect(page).toHaveURL(/\/applications/);
    await expect(page.getByText("Votre dossier est en cours d'étude")).toBeVisible();
    await expect(page.getByText("En attente")).toBeVisible();

    // 3. Décision du personnel : le vrai admin accepte la candidature
    const review = await admin.post("UserProgram/applications/review", {
      data: { permanentCode, decisions: [{ title, status: "Accepted" }] },
    });
    expect(review.status(), await review.text()).toBe(200);

    // 4. L'étudiant actualise sa page : il est admis et choisit de suivre le programme
    await page.getByRole("button", { name: "Actualiser" }).click();
    await expect(page.getByText("Félicitations, vous êtes admis")).toBeVisible();
    await page.getByRole("button", { name: "Suivre ce programme" }).click();
    await page.getByRole("button", { name: "Enregistrer mes réponses" }).click();
    await page.getByRole("button", { name: "Oui, confirmer" }).click();

    // Première inscription : le front ouvre l'espace étudiant
    await expect(page).toHaveURL(/\/studentspace/);

    // 5. Ce que la base contient : la candidature est « Enrolled »
    // (la lecture des programmes d'un étudiant est la route GET Program/{code})
    const read = await admin.get(`Program/${permanentCode}`);
    expect(read.status(), await read.text()).toBe(200);
    const programs = await read.json();
    expect(programs.find((p) => p.title === title)?.status).toBe("Enrolled");

    await admin.dispose();
    expectNoApiFailures(failures);
  });
});
