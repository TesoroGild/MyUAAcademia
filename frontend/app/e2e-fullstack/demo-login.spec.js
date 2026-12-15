import { test, expect } from "@playwright/test";

// Aucune interception réseau ici : le navigateur parle au vrai front, qui parle à la vraie API,
// branchée sur un PostgreSQL migré et rempli par le seed (comptes démo DEMO-xxx-001/002).
test.describe("Connexion démo (vraie API, vraie base)", () => {
  test("un étudiant démo se connecte et garde sa session au rechargement", async ({ page }) => {
    await page.goto("/login/user");

    // La réponse attendue est celle de l'API réelle, pas une réponse simulée
    const reponse = page.waitForResponse(
      (r) => r.url().includes("/Auth/demo-login") && r.request().method() === "POST",
    );
    await page.getByText("Connexion démo →").click();
    expect((await reponse).status()).toBe(200);

    await expect(page).toHaveURL(/\/studentspace/);

    // Le vrai cookie de session, posé par l'API
    const cookies = await page.context().cookies();
    expect(cookies.map((c) => c.name)).toContain("SESSION_ID");

    // Au rechargement, le front se reconnecte avec ce cookie auprès de l'API
    await page.reload();
    await expect(page).toHaveURL(/\/studentspace/);
  });
});
