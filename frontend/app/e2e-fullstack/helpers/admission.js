import { expect } from "@playwright/test";

export const PASSWORD = "Secure123!";

// Le code permanent de l'étudiant se calcule à partir du nom, du prénom, de la date de naissance et du sexe :
// deux étudiants identiques reçoivent un 409 « L'étudiant existe déjà ». Chaque étudiant créé par un test
// reçoit donc une date de naissance différente (28 jours × 12 mois × 21 ans = 7056 dates, parcourues à la suite
// à partir d'un point de départ aléatoire : aucun doublon dans une exécution, très peu entre deux exécutions).
const DATES = 28 * 12 * 21;
let nextDate = Math.floor(Math.random() * DATES);

export const uniqueBirthDay = () => {
  const n = nextDate++ % DATES;
  const day = String((n % 28) + 1).padStart(2, "0");
  const month = String((Math.floor(n / 28) % 12) + 1).padStart(2, "0");
  const year = 1980 + Math.floor(n / (28 * 12));
  return `${day}/${month}/${year}`;
};

// Même saisie que la suite mockée (déjà validée contre le vrai DOM), avec un courriel et une date de naissance uniques.
export const fillAdmissionForm = async (page, email, birthDayText = uniqueBirthDay()) => {
  await page.fill('input[name="lastname"]', "Testeur");
  await page.fill('input[name="firstname"]', "Reel");
  await page.selectOption('select[name="sexe"]', "F");

  // react-datepicker : on tape la date, Tab ferme le calendrier (voir e2e/admission.spec.js pour le détail)
  const birthDay = page.getByPlaceholder("jj/mm/aaaa");
  await birthDay.click();
  await birthDay.fill(birthDayText);
  await birthDay.press("Tab");
  await expect(page.locator(".react-datepicker-popper")).toHaveCount(0);
  await expect(birthDay).toHaveValue(birthDayText);

  await page.fill('input[name="nationality"]', "Japonaise");
  await page.fill('input[name="personalEmail"]', email);
  // Champ téléphone en mode international : l'indicatif +1 est tapé, sinon « 514… » serait lu comme +51
  await page.locator('input[type="tel"]').fill("+15145550123");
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
