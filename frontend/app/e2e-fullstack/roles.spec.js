import { test, expect } from "@playwright/test";
import { demoLoginThroughUi, expectNoApiFailures, watchApiFailures } from "./helpers/page.js";

// Un parcours complet par rôle démo, sur la vraie API : connexion, espace du rôle, une page de la barre latérale, déconnexion.
// Les comptes DEMO-xxx viennent du seed ; aucune donnée n'est créée.
const ROLES = [
  {
    role: "student",
    protectedPath: "/studentspace",
    loginPath: "/login/user",
    button: /Étudiant/,
    home: /\/studentspace/,
    badge: "Étudiant",
    link: "Candidatures",
    linkUrl: /\/applications$/,
  },
  {
    role: "professor",
    protectedPath: "/professorspace",
    loginPath: "/login/employee",
    button: /Professeur/,
    home: /\/professorspace/,
    badge: "Professeur",
    link: "Saisie des notes",
    linkUrl: /\/professor\/grades$/,
  },
  {
    role: "admin",
    protectedPath: "/adminspace",
    loginPath: "/login/employee",
    button: /Administrateur/,
    home: /\/adminspace/,
    badge: "Administrateur",
    link: "Emplois du temps",
    linkUrl: /\/adminplanning$/,
  },
  {
    role: "director",
    protectedPath: "/adminspace",
    loginPath: "/login/employee",
    button: /Directeur/,
    home: /\/adminspace/,
    badge: "Directeur",
    link: "Emplois du temps",
    linkUrl: /\/adminplanning$/,
  },
  {
    role: "secretary",
    protectedPath: "/adminspace",
    loginPath: "/login/employee",
    button: /Secrétaire/,
    home: /\/adminspace/,
    badge: "Secrétaire",
    link: "Emplois du temps",
    linkUrl: /\/adminplanning$/,
  },
];

test.describe("Parcours par rôle démo (vraie API, vraie base)", () => {
  for (const r of ROLES) {
    test(`${r.role} : connexion, navigation, déconnexion`, async ({ page }) => {
      const failures = watchApiFailures(page);

      await demoLoginThroughUi(page, { loginPath: r.loginPath, buttonName: r.button });
      await expect(page).toHaveURL(r.home);

      const sidebar = page.locator("#app-sidebar");
      await expect(sidebar.getByText(r.badge, { exact: true })).toBeVisible();

      await sidebar.getByRole("link", { name: r.link }).click();
      await expect(page).toHaveURL(r.linkUrl);

      // Déconnexion : la vraie API supprime le cookie, le front revient à la page de connexion de son profil
      await sidebar.getByRole("button", { name: "Déconnexion" }).click();
      await expect(page).toHaveURL(/\/login\/(user|employee)$/);
      const cookies = await page.context().cookies();
      expect(cookies.map((c) => c.name)).not.toContain("SESSION_ID");

      // Sans session, une page protégée renvoie à la connexion
      await page.goto(r.protectedPath);
      await expect(page).toHaveURL(/\/login\//);

      expectNoApiFailures(failures);
    });
  }
});
