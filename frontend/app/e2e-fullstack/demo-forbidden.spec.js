import { test, expect } from "@playwright/test";
import { loginAsDemo, loginAsE2EAdmin, uniqueSuffix } from "./helpers/api.js";
import { demoLoginThroughUi, expectNoApiFailures, watchApiFailures } from "./helpers/page.js";

const newProgram = (suffix) => ({
  title: `E2E-${suffix}`,
  programName: `Programme E2E ${suffix}`,
  descriptions: "Créé par un test de bout en bout.",
  grade: "Certificate",
  department: "Informatique",
  faculty: "Sciences",
  // Comme le formulaire du front, qui envoie le code de l'employé connecté
  employeeCode: "E2E-ADM-001",
});

// Un vrai refus du back : les comptes démo ne peuvent pas modifier le catalogue (politique NotDemo).
test.describe("Compte démo en lecture seule (vraie API, vraie base)", () => {
  test("l'API refuse la création d'un programme au compte démo, et l'accepte à l'admin réel", async () => {
    const program = newProgram(uniqueSuffix());

    const demo = await loginAsDemo("admin");
    const refused = await demo.post("Program/program", { data: program });
    expect(refused.status()).toBe(403);
    expect((await refused.json()).code).toBe("DEMO_ACCOUNT");
    await demo.dispose();

    // Contrôle : le même appel avec le vrai admin réussit, et le programme est bien en base
    const admin = await loginAsE2EAdmin();
    const created = await admin.post("Program/program", { data: program });
    // Le corps de la réponse est joint au message : en cas de 400, on lit la raison dans le rapport
    expect(created.status(), await created.text()).toBe(200);
    const programs = await (await admin.get("Program/programs")).json();
    expect(programs.map((p) => p.title)).toContain(program.title);
    await admin.dispose();
  });

  test("l'interface affiche la bannière quand le back répond 403 DEMO_ACCOUNT", async ({ page }) => {
    const failures = watchApiFailures(page);
    const suffix = uniqueSuffix();

    await demoLoginThroughUi(page, { loginPath: "/login/employee", buttonName: /Administrateur/ });
    await expect(page).toHaveURL(/\/adminspace/);
    await page.goto("/employee/program/program");

    await page.getByRole("button", { name: "Nouveau programme" }).click();
    const form = page.locator("form");
    await form.getByPlaceholder("ex. INF-BACC").fill(`E2E-${suffix}`);
    await form.getByPlaceholder("ex. Baccalauréat en informatique").fill(`Programme E2E ${suffix}`);
    await form.getByPlaceholder("Décrivez le programme...").fill("Refusé pour un compte démo.");
    // Le premier choix de chaque liste est « Sélectionner » (désactivé) : on prend le suivant
    for (const select of await form.locator("select").all()) {
      await select.selectOption({ index: 1 });
    }

    const reponse = page.waitForResponse(
      (r) => r.url().includes("/Program/program") && r.request().method() === "POST",
    );
    await form.getByRole("button", { name: "Créer le programme" }).click();
    const response = await reponse;
    expect(response.status()).toBe(403);
    expect((await response.json()).code).toBe("DEMO_ACCOUNT");

    await expect(page.getByText("Compte de démonstration : cette action est désactivée.")).toBeVisible();

    expectNoApiFailures(failures);
  });
});
