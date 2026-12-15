import { test, expect } from "@playwright/test";

const STUDENT_ACTIVE = {
  userRole: "Student",
  permanentCode: "CHEW7758200122",
  firstName: "Wei",
  lastName: "Chen",
  phase: "active",
  hasPendingResponse: false,
};
const STUDENT_NONE = { ...STUDENT_ACTIVE, phase: "none" };

const json = (route, status, body) =>
  route.fulfill({ status, contentType: "application/json", body: JSON.stringify(body) });

// Simule une session : la connexion ET sa revalidation (/Auth/reconnect) renvoient le même utilisateur.
// Sans ça, un rappel de /Auth/reconnect après la connexion répondrait 401 et l'intercepteur déconnecterait.
const mockSession = async (page, user) => {
  await page.route("**/Auth/login2", (route) => json(route, 200, user));
  await page.route("**/Auth/reconnect", (route) => json(route, 200, user));
};

test.describe("Auth — Login étudiant", () => {
  test.beforeEach(async ({ page }) => {
    // Filet de sécurité : aucun appel ne part vers le vrai back.
    // Un appel non prévu répondrait 401 (pas de vrai cookie) et l'intercepteur renverrait à la connexion.
    // Playwright applique les routes dans l'ordre inverse de leur déclaration :
    // celles déclarées dans les tests passent donc avant ce filet.
    await page.route("**/api/**", (route) => {
      console.log("[mock par défaut]", route.request().method(), route.request().url());
      return json(route, 200, []);
    });
    // Le bandeau de réveil du serveur appelle /health au chargement : sans réponse, il apparaîtrait après 3 s et décalerait la page
    await page.route("**/health", (route) =>
      json(route, 200, { success: true, message: "L'API et la base répondent." }),
    );
    // Pas de session au chargement de la page de connexion
    await page.route("**/Auth/reconnect", (route) => json(route, 401, {}));
    await page.goto("/login/user");
  });

  const login = async (page) => {
    await page.fill("#code", "CHEW7758200122");
    await page.fill("#pwd", "Wei1234567!");
    await page.click('button[type="submit"]');
  };

  test("login réussi redirige vers studentspace", async ({ page }) => {
    await mockSession(page, STUDENT_ACTIVE);
    await login(page);
    await expect(page).toHaveURL(/\/studentspace/, { timeout: 10000 });
  });

  test("le sidebar est présent après login", async ({ page }) => {
    await mockSession(page, STUDENT_ACTIVE);
    await login(page);
    await page.waitForURL(/\/studentspace/);
    await expect(page.getByText("Factures")).toBeVisible();
    await expect(page.getByText("Candidatures")).toBeVisible();
  });

  test("un étudiant sans candidature arrive sur Candidatures", async ({ page }) => {
    await mockSession(page, STUDENT_NONE);
    await page.route("**/UserProgram/applications/me", (route) => json(route, 200, []));
    await login(page);
    await expect(page).toHaveURL(/\/applications/, { timeout: 10000 });
    await expect(page.getByText("Choisissez vos programmes")).toBeVisible();
  });

  test("déconnexion redirige vers login étudiants", async ({ page }) => {
    await mockSession(page, STUDENT_ACTIVE);
    await page.route("**/Auth/logout", (route) => json(route, 200, { success: true }));
    await login(page);
    await page.waitForURL(/\/studentspace/);
    await page.getByText("Déconnexion").click();
    await expect(page).toHaveURL("/login/user", { timeout: 10000 });
  });

  test("déconnexion dans un autre onglet : le second onglet revient à la connexion", async ({ page, context }) => {
    await mockSession(page, STUDENT_ACTIVE);
    await page.route("**/Auth/logout", (route) => json(route, 200, { success: true }));
    await login(page);
    await page.waitForURL(/\/studentspace/);

    // Second onglet du même navigateur : il partage le localStorage, donc la session
    const other = await context.newPage();
    await other.route("**/api/**", (route) => json(route, 200, []));
    await mockSession(other, STUDENT_ACTIVE);
    await other.goto("/studentspace");
    await expect(other.getByText("Factures")).toBeVisible();

    await page.getByText("Déconnexion").click();
    await expect(page).toHaveURL("/login/user", { timeout: 10000 });
    await expect(other).toHaveURL(/\/login\/user/, { timeout: 10000 });
  });

  test("reconnexion refusée (compte suspendu) : retour à la connexion employé avec le message", async ({ page }) => {
    await page.route("**/Auth/reconnect", (route) =>
      json(route, 403, {
        success: false,
        code: "ACCOUNT_SUSPENDED",
        message: "Votre compte est suspendu. Contactez l'administration.",
      }),
    );
    // Un employé était connecté : le navigateur a encore son user en localStorage
    await page.goto("/home");
    await page.evaluate(() => {
      localStorage.setItem("user", JSON.stringify({ code: "DUPM123", userRole: "Professor" }));
      localStorage.setItem("userRole", "Professor");
    });
    await page.goto("/professorspace");

    await expect(page).toHaveURL("/login/employee", { timeout: 10000 });
    await expect(page.getByText("Votre compte est suspendu. Contactez l'administration.")).toBeVisible();
    expect(await page.evaluate(() => localStorage.getItem("user"))).toBeNull();
  });

  test("credentials incorrects affichent le message du back", async ({ page }) => {
    await page.route("**/Auth/login2", (route) => json(route, 401, { message: "Identifiants incorrects" }));
    await page.fill("#code", "WRONGCODE");
    await page.fill("#pwd", "wrongpassword");
    await page.click('button[type="submit"]');
    await expect(page.getByText("Identifiants incorrects")).toBeVisible();
    await expect(page).toHaveURL(/\/login\/user/);
  });

  test("connexion démo en un clic, sans identifiant", async ({ page }) => {
    let demoBody = null;
    await page.route("**/Auth/reconnect", (route) => json(route, 200, STUDENT_ACTIVE));
    await page.route("**/Auth/demo-login", (route) => {
      demoBody = route.request().postDataJSON();
      return json(route, 200, STUDENT_ACTIVE);
    });
    await page.getByText("Connexion démo →").click();
    await expect(page).toHaveURL(/\/studentspace/, { timeout: 10000 });
    expect(demoBody).toEqual({ role: "student" });
  });
});
