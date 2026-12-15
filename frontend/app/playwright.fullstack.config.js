// @ts-check
import { defineConfig } from "@playwright/test";

/**
 * Suite Playwright « full-stack » : vrai front, vraie API, vrai PostgreSQL.
 * Aucune interception du réseau : voir e2e-fullstack/README.md (la suite mockée reste dans ./e2e).
 *
 * Choix volontaires :
 * - workers: 1 et fullyParallel: false : une seule base partagée, les tests ne s'exécutent pas en même temps ;
 * - retries: 0 : un test instable doit se voir, pas passer au second essai.
 */
export default defineConfig({
  testDir: "./e2e-fullstack",
  timeout: 60000,
  fullyParallel: false,
  workers: 1,
  retries: 0,
  forbidOnly: !!process.env.CI,

  reporter: [["list"], ["html", { outputFolder: "playwright-report-fullstack", open: "never" }]],
  outputDir: "test-results-fullstack",

  use: {
    baseURL: process.env.FULLSTACK_BASE_URL ?? "http://localhost:5173",
    headless: true,
    // Les cartes de connexion démo flottent en boucle (CSS) : Playwright n'attend jamais qu'elles soient stables.
    // Le front coupe cette animation avec prefers-reduced-motion, on le demande au navigateur.
    reducedMotion: "reduce",
    trace: "retain-on-failure",
    screenshot: "only-on-failure",
    actionTimeout: 10000,
    navigationTimeout: 15000,
  },

  projects: [{ name: "chromium", use: { browserName: "chromium" } }],

  // En CI, le workflow démarre déjà le front et l'API (et attend qu'ils répondent) : on réutilise le serveur.
  // En local, seul le front est démarré ici ; l'API et PostgreSQL se lancent à part (voir le README du dossier).
  webServer: {
    command: "npm run dev",
    url: process.env.FULLSTACK_BASE_URL ?? "http://localhost:5173",
    reuseExistingServer: true,
    timeout: 120 * 1000,
  },
});
