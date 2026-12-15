import { test, expect } from "@playwright/test";
import { loginAsE2EAdmin, uniqueSuffix } from "./helpers/api.js";
import { PASSWORD } from "./helpers/admission.js";
import { createCourseSession, createProgram } from "./helpers/catalogue.js";
import { expectNoApiFailures, watchApiFailures } from "./helpers/page.js";
import { admitStudent, enrollInProgram } from "./helpers/student.js";

// Frais fixes ajoutés par le back à chaque facture (UserCourseService) : 245 + 120 + 120 + 250, moins 120 d'ajustements
const FIXED_FEES = 245 + 120 + 120 + 250 - 120;

test.describe("Inscription à un cours et facture (vraie API, vraie base)", () => {
  test("l'étudiant s'inscrit à un cours de sa session ouverte et reçoit la facture calculée", async ({ page }) => {
    const failures = watchApiFailures(page);
    const suffix = uniqueSuffix();
    const admin = await loginAsE2EAdmin();

    // Préparation, avec de vrais appels authentifiés : programme, salle, cours et séance, puis un étudiant inscrit au programme
    const title = await createProgram(admin, suffix);
    const course = await createCourseSession(admin, title, suffix, { price: 400 });
    const permanentCode = await admitStudent(page);
    await enrollInProgram(admin, permanentCode, title);

    // Connexion de l'étudiant par l'interface
    await page.fill("#pwd", PASSWORD);
    await page.locator('button[type="submit"]').click();
    await expect(page).toHaveURL(/\/studentspace/);

    // Inscription au cours dans la session ouverte
    await page.goto("/subscribe");
    await expect(page.getByText(`Session ${course.label}`)).toBeVisible();
    await page
      .getByRole("row", { name: new RegExp(course.sigle) })
      .getByRole("button", { name: "Ajouter" })
      .click();

    const registration = page.waitForResponse(
      (r) => r.url().includes("/UserCourse/students-courses") && r.request().method() === "POST",
    );
    await page.getByRole("button", { name: "Confirmer l'inscription" }).click();
    expect((await registration).status()).toBe(200);

    // La facture de la session. La session ouverte à l'inscription est un onglet de /bill/courses, et c'est l'onglet ouvert
    // par défaut tant que sa facture reste à payer : la facture s'affiche sans rien cliquer.
    await page.goto("/bill/courses");
    await expect(
      page.getByRole("row", { name: new RegExp(`Total général.*${400 + FIXED_FEES}\\.00 \\$`) }).first(),
    ).toBeVisible();

    // L'historique liste aussi toutes les factures : la même facture s'ouvre depuis sa ligne
    await page.getByRole("button", { name: /Historique de toutes mes factures/ }).click();
    // .last() : l'historique vient après les onglets, qui peuvent porter le même libellé de session
    await page
      .getByRole("button", { name: new RegExp(course.label) })
      .last()
      .click();

    // .first() : si la session ouverte est aussi la session affichée par les onglets, la facture apparaît deux fois
    await expect(page.getByText(course.sigle).first()).toBeVisible();
    await expect(page.getByRole("row", { name: /Sous-total cours.*400\.00 \$/ }).first()).toBeVisible();
    await expect(
      page.getByRole("row", { name: new RegExp(`Total général.*${400 + FIXED_FEES}\\.00 \\$`) }).first(),
    ).toBeVisible();

    // Ce que la base contient : une seule facture, pour cette session, au montant du cours
    const read = await admin.get(`Bill/bills/${permanentCode}`);
    expect(read.status(), await read.text()).toBe(200);
    const bills = await read.json();
    expect(bills).toHaveLength(1);
    expect(bills[0]).toMatchObject({ sessionStudy: course.session, yearStudy: course.year, amount: course.price });

    await admin.dispose();
    expectNoApiFailures(failures);
  });
});
