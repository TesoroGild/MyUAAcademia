import { test, expect } from "@playwright/test";
import { loginAsE2EAdmin, uniqueSuffix } from "./helpers/api.js";
import { PASSWORD } from "./helpers/admission.js";
import { createCourseSession, createProgram } from "./helpers/catalogue.js";
import { expectNoApiFailures, watchApiFailures } from "./helpers/page.js";
import { admitStudent, enrollInProgram, registerToCourse } from "./helpers/student.js";

// Total de la facture d'un cours à 400 $ : 400 + 245 + 120 + 120 + 250 - 120 (frais fixes du back)
const TOTAL = 400 + 245 + 120 + 120 + 250 - 120;

test.describe("Paiement d'une facture (vraie API, vraie base)", () => {
  test("l'étudiant paie sa facture par le formulaire et le paiement est enregistré en base", async ({ page }) => {
    const failures = watchApiFailures(page);
    const suffix = uniqueSuffix();
    const admin = await loginAsE2EAdmin();

    // Préparation avec de vrais appels authentifiés : catalogue, étudiant inscrit au programme, inscription au cours (facture créée)
    const title = await createProgram(admin, suffix);
    const course = await createCourseSession(admin, title, suffix, { price: 400 });
    const permanentCode = await admitStudent(page);
    await enrollInProgram(admin, permanentCode, title);
    await registerToCourse(permanentCode, course.ccourseId, title);

    // Connexion, puis la facture dans l'historique, et le bouton de paiement
    await page.fill("#pwd", PASSWORD);
    await page.locator('button[type="submit"]').click();
    await expect(page).toHaveURL(/\/studentspace/);

    await page.goto("/bill/courses");
    await page.getByRole("button", { name: /Historique de toutes mes factures/ }).click();
    await page
      .getByRole("button", { name: new RegExp(course.label) })
      .last()
      .click();
    await page.getByRole("button", { name: "Payer cette facture" }).first().click();
    await expect(page).toHaveURL(/\/payment\/courses/);

    // Formulaire de paiement (la carte doit commencer par 4, comme le demande le champ)
    await page.fill("#full_name", "Reel Testeur");
    await page.fill("#card-number-input", "4111111111111111");
    await page.fill("#card-expiration-input", "12/30");
    await page.keyboard.press("Tab");
    await page.fill("#cvv-input", "123");

    // Le front confirme le paiement par une boîte de dialogue du navigateur
    let dialogMessage = null;
    page.once("dialog", async (dialog) => {
      dialogMessage = dialog.message();
      await dialog.accept();
    });
    const payment = page.waitForResponse((r) => r.url().includes("/Bill/pay") && r.request().method() === "PUT");
    await page.getByRole("button", { name: "Payer", exact: true }).click();
    expect((await payment).status()).toBe(200);
    await expect(page).toHaveURL(/\/bill\/courses/);
    expect(dialogMessage).toContain("Paiement effectué");

    // Ce que la base contient : un paiement enregistré, avec sa date
    const read = await admin.get(`Bill/bills/${permanentCode}`);
    expect(read.status(), await read.text()).toBe(200);
    const [bill] = await read.json();
    expect(bill.amountPaid).toBeGreaterThan(0);
    expect(bill.dateOfPaiement).toBeTruthy();

    // Ce que le front affiche : le solde de l'historique correspond à ce que la base a enregistré
    const balance = TOTAL - bill.amountPaid;
    const expected = balance <= 0 ? "Réglée" : `Solde : ${balance.toFixed(2)} $`;
    await page.getByRole("button", { name: /Historique de toutes mes factures/ }).click();
    await expect(
      page.getByRole("button", { name: new RegExp(`${course.label}.*${expected.replace(/[$.]/g, "\\$&")}`) }),
    ).toBeVisible();

    await admin.dispose();
    expectNoApiFailures(failures);
  });
});
