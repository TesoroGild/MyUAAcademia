import { test, expect } from "@playwright/test";
import { loginAsE2EAdmin, uniqueSuffix } from "./helpers/api.js";
import { PASSWORD } from "./helpers/admission.js";
import { createCourseSession, createProgram } from "./helpers/catalogue.js";
import { expectNoApiFailures, watchApiFailures } from "./helpers/page.js";
import { admitStudent, enrollInProgram, registerToCourse } from "./helpers/student.js";

// Total de la facture d'un cours à 400 $ : 400 + 245 + 120 + 120 + 250 - 120 (frais fixes du back)
const TOTAL = 400 + 245 + 120 + 120 + 250 - 120;

test.describe("Paiement d'une facture (vraie API, vraie base)", () => {
  test("l'étudiant paie une partie de sa facture et le montant est enregistré en base", async ({ page }) => {
    const failures = watchApiFailures(page);
    const suffix = uniqueSuffix();
    const admin = await loginAsE2EAdmin();

    // Préparation avec de vrais appels authentifiés : catalogue, étudiant inscrit au programme, inscription au cours (facture créée)
    const title = await createProgram(admin, suffix);
    const course = await createCourseSession(admin, title, suffix, { price: 400 });
    const permanentCode = await admitStudent(page);
    await enrollInProgram(admin, permanentCode, title);
    await registerToCourse(permanentCode, course.ccourseId, title);

    // Connexion, puis la facture dans l'historique, et la page de paiement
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

    // Paiement partiel : la fenêtre demande le montant, la carte est désactivée (paiement de démonstration)
    const amount = 250.5;
    await page.getByRole("button", { name: "Payer (démo)" }).click();
    await page.getByLabel("Montant ($)").fill("250,50");
    const payment = page.waitForResponse((r) => r.url().includes("/Bill/pay") && r.request().method() === "PUT");
    await page.getByRole("button", { name: "Confirmer le paiement" }).click();
    expect((await payment).status()).toBe(200);

    // Retour sur les factures avec le message renvoyé par le back
    await expect(page).toHaveURL(/\/bill\/courses/);
    await expect(page.getByRole("status").filter({ hasText: "Paiement enregistré." })).toBeVisible();

    // Ce que la base contient : le montant saisi, avec la date du paiement
    const read = await admin.get(`Bill/bills/${permanentCode}`);
    expect(read.status(), await read.text()).toBe(200);
    const [bill] = await read.json();
    expect(bill.amountPaid).toBeCloseTo(amount, 2);
    expect(bill.dateOfPaiement).toBeTruthy();

    // Ce que le front affiche : le solde de l'historique correspond à ce que la base a enregistré
    const expected = `Solde : ${(TOTAL - bill.amountPaid).toFixed(2)} $`;
    await page.getByRole("button", { name: /Historique de toutes mes factures/ }).click();
    await expect(
      page.getByRole("button", { name: new RegExp(`${course.label}.*${expected.replace(/[$.]/g, "\\$&")}`) }),
    ).toBeVisible();

    await admin.dispose();
    expectNoApiFailures(failures);
  });
});
