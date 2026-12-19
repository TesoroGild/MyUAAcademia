import { test, expect } from "@playwright/test";

// Tous les appels au back sont simulés : rien n'est créé en base, le test est stable en CI.
const PROGRAM = {
  title: "Création littéraire",
  programName: "Création littéraire",
  grade: "Certificate", // enum envoyé par le back
  descriptions: "",
  department: "",
  faculty: "Arts",
};

const REGISTERED = {
  permanentCode: "TEST15069501",
  firstName: "E2E",
  lastName: "Testeur",
  personalEmail: "e2e.testeur@test.com",
};

// Simule le back. Renvoie un objet qui garde le corps de la requête d'admission pour les vérifications.
const mockBackend = async (page) => {
  const captured = { admissionBody: null };

  await page.route("**/*", async (route) => {
    const req = route.request();
    const url = req.url();

    // Le bandeau de réveil du serveur appelle /health au chargement : sans réponse, il apparaîtrait après 3 s et décalerait la page
    if (/\/health$/.test(url)) {
      return route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({ success: true, message: "L'API et la base répondent." }),
      });
    }
    // Pas de session au chargement de l'app
    if (url.includes("/Auth/reconnect")) {
      return route.fulfill({ status: 401, contentType: "application/json", body: "{}" });
    }
    // Programmes d'un niveau (page /programs/Certificate)
    if (/\/Program\/programs\/Certificate$/.test(url)) {
      return route.fulfill({ status: 200, contentType: "application/json", body: JSON.stringify([PROGRAM]) });
    }
    // Liste complète (sélecteur du formulaire)
    if (/\/Program\/programs$/.test(url)) {
      return route.fulfill({ status: 200, contentType: "application/json", body: JSON.stringify([PROGRAM]) });
    }
    // Création du compte (admission publique)
    if (/\/User\/student$/.test(url) && req.method() === "POST") {
      captured.admissionBody = req.postData() ?? "";
      return route.fulfill({ status: 200, contentType: "application/json", body: JSON.stringify(REGISTERED) });
    }
    return route.continue();
  });

  return captured;
};

const fillForm = async (page) => {
  await page.fill('input[name="lastname"]', "Testeur");
  await page.fill('input[name="firstname"]', "E2E");
  await page.selectOption('select[name="sexe"]', "F");

  // react-datepicker : on tape la date, puis Tab ferme le calendrier et passe au champ suivant.
  // Pas Échap : il redonne le focus au champ de date un peu plus tard (setTimeout), et sur une
  // machine lente la saisie suivante atterrissait dans la date (« 15/06/1995Japonaise »).
  const birthDay = page.getByPlaceholder("jj/mm/aaaa");
  await birthDay.click();
  await birthDay.fill("15/06/1995");
  await birthDay.press("Tab");
  await expect(page.locator(".react-datepicker-popper")).toHaveCount(0);
  await expect(birthDay).toHaveValue("15/06/1995");

  await page.fill('input[name="nationality"]', "Japonaise");
  await page.fill('input[name="personalEmail"]', "e2e.testeur@test.com");
  // react-phone-number-input en mode international : le champ attend l'indicatif, sans quoi « 514… » serait lu comme +51
  await page.locator('input[type="tel"]').fill("+15145550123");
  await page.fill('input[name="streetAddress"]', "1234 rue des Tests, Montréal, QC");

  await page.getByPlaceholder("Au moins 10 caractères").fill("Secure123!");
  await page.getByPlaceholder("Répétez votre mot de passe").fill("Secure123!");
};

test.describe("Flow Admission complet", () => {
  test("Accueil → programme → formulaire → vérification → paiement → confirmation", async ({ page }) => {
    const captured = await mockBackend(page);

    // 1. Accueil → Certificat (l'URL contient l'enum, pas le libellé)
    await page.goto("/");
    await page.getByText("Certificat").first().click();
    await expect(page).toHaveURL(/\/programs\/Certificate/);

    // 2. Admission depuis la page du niveau
    await page.getByText("Admission").first().click();
    await expect(page).toHaveURL(/\/admission/);

    // 3. Formulaire
    await fillForm(page);
    await page.getByRole("button", { name: /continuer/i }).click();
    await expect(page).toHaveURL(/\/admission\/verify/);

    // 4. Vérification : un programme → frais de 120 $
    await expect(page.getByText("Frais de dossier : 120 $ (1 × 120 $)")).toBeVisible();
    await page.getByRole("button", { name: /confirmer et passer au paiement/i }).click();
    await expect(page).toHaveURL(/\/admission\/payment/);

    // Contrat avec le back : le mot de passe part dans le champ « password »
    expect(captured.admissionBody).toContain('name="password"');
    expect(captured.admissionBody).toContain('name="programTitle"');
    expect(captured.admissionBody).toContain("+15145550123");

    // 5. Paiement simulé
    await page.getByText("Remplissage auto").click();
    await page.getByRole("button", { name: /payer/i }).click();

    // 6. Confirmation : code permanent et reçu
    await expect(page).toHaveURL(/\/admission\/bill/, { timeout: 15000 });
    await expect(page.getByText(REGISTERED.permanentCode)).toBeVisible();
    await expect(page.getByText("Reçu de paiement")).toBeVisible();
  });

  test("Sans programme : compte créé gratuitement, sans étape de paiement", async ({ page }) => {
    const captured = await mockBackend(page);

    await page.goto("/admission");
    await fillForm(page);
    await page.getByRole("button", { name: /continuer/i }).click();
    await expect(page).toHaveURL(/\/admission\/verify/);

    await expect(page.getByText("Frais de dossier : 0 $")).toBeVisible();
    await page.getByRole("button", { name: /créer mon compte/i }).click();

    // On saute directement à la confirmation
    await expect(page).toHaveURL(/\/admission\/bill/);
    await expect(page.getByText("Compte créé avec succès")).toBeVisible();
    await expect(page.getByText(REGISTERED.permanentCode)).toBeVisible();
    await expect(page.getByText("Reçu de paiement")).toHaveCount(0);

    // Aucun programme envoyé au back
    expect(captured.admissionBody).not.toContain('name="programTitle"');

    // « Me connecter » pré-remplit le code permanent
    await page.getByRole("button", { name: /me connecter/i }).click();
    await expect(page).toHaveURL(/\/login\/user/);
    await expect(page.locator("#code")).toHaveValue(REGISTERED.permanentCode);
  });
});
