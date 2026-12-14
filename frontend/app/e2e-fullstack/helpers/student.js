import { expect } from "@playwright/test";
import { loginApi, uniqueSuffix } from "./api.js";
import { PASSWORD, fillAdmissionForm } from "./admission.js";

/**
 * Crée un étudiant par la vraie page d'admission (sans programme, donc sans paiement) et renvoie son code permanent.
 * À la fin, le navigateur est sur la page de connexion étudiante, code pré-rempli, mot de passe PASSWORD à saisir.
 */
export async function admitStudent(page) {
  await page.goto("/admission");
  await fillAdmissionForm(page, `etu.${uniqueSuffix().toLowerCase()}@e2e.invalid`);
  await page.getByRole("button", { name: /continuer/i }).click();
  await expect(page).toHaveURL(/\/admission\/verify/);

  const creation = page.waitForResponse((r) => r.url().includes("/User/student") && r.request().method() === "POST");
  await page.getByRole("button", { name: /créer mon compte/i }).click();
  expect((await creation).status()).toBe(200);
  await expect(page).toHaveURL(/\/admission\/bill/);

  await page.getByRole("button", { name: /me connecter/i }).click();
  await expect(page).toHaveURL(/\/login\/user/);
  const permanentCode = await page.locator("#code").inputValue();
  expect(permanentCode).not.toBe("");
  return permanentCode;
}

/**
 * Fait passer l'étudiant de « compte créé » à « inscrit au programme » avec de vrais appels authentifiés :
 * il postule, le vrai admin accepte, il répond qu'il suit le programme.
 * Le parcours visible de cette suite est dans applications.spec.js ; ici on prépare seulement le terrain.
 */
export async function enrollInProgram(admin, permanentCode, title) {
  const student = await loginApi("Auth/login2", { permanentCode, pwd: PASSWORD });

  const apply = await student.post("UserProgram/applications/apply", { data: { titles: [title] } });
  expect(apply.status(), await apply.text()).toBe(200);

  const review = await admin.post("UserProgram/applications/review", {
    data: { permanentCode, decisions: [{ title, status: "Accepted" }] },
  });
  expect(review.status(), await review.text()).toBe(200);

  const respond = await student.post("UserProgram/applications/respond", {
    data: { decisions: [{ title, status: "Enrolled" }] },
  });
  expect(respond.status(), await respond.text()).toBe(200);

  await student.dispose();
}

/** Inscrit l'étudiant à une séance avec son propre compte (vrai appel authentifié) : la facture de la session est créée par le back. */
export async function registerToCourse(permanentCode, ccourseId, programTitle) {
  const student = await loginApi("Auth/login2", { permanentCode, pwd: PASSWORD });
  const response = await student.post("UserCourse/students-courses", {
    data: { cCourseIdsToAdd: [ccourseId], cCourseIdsToDrop: [], permanentCodes: [permanentCode], programTitle },
  });
  expect(response.status(), await response.text()).toBe(200);
  await student.dispose();
}
