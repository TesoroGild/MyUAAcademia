import { expect } from "@playwright/test";

export const PASSWORD = "Secure123!";

// Même saisie que la suite mockée (déjà validée contre le vrai DOM), avec un courriel unique par exécution.
export const fillAdmissionForm = async (page, email) => {
  await page.fill('input[name="lastname"]', "Testeur");
  await page.fill('input[name="firstname"]', "Reel");
  await page.selectOption('select[name="sexe"]', "F");

  // react-datepicker : on tape la date, Tab ferme le calendrier (voir e2e/admission.spec.js pour le détail)
  const birthDay = page.getByPlaceholder("jj/mm/aaaa");
  await birthDay.click();
  await birthDay.fill("15/06/1995");
  await birthDay.press("Tab");
  await expect(page.locator(".react-datepicker-popper")).toHaveCount(0);
  await expect(birthDay).toHaveValue("15/06/1995");

  await page.fill('input[name="nationality"]', "Japonaise");
  await page.fill('input[name="personalEmail"]', email);
  await page.locator('input[type="tel"]').fill("5145550123");
  await page.fill('input[name="streetAddress"]', "1234 rue des Tests, Montréal, QC");

  await page.getByPlaceholder("Au moins 10 caractères").fill(PASSWORD);
  await page.getByPlaceholder("Répétez votre mot de passe").fill(PASSWORD);
};

/** Choisit un programme dans le sélecteur du formulaire (react-select, menu rendu dans le body). */
export const selectProgram = async (page, title) => {
  await page.locator(".select__control").click();
  await page.keyboard.type(title);
  await page.locator(".select__option", { hasText: title }).first().click();
};
