import { expect } from "@playwright/test";

/** Crée un programme avec le vrai admin (même corps que le formulaire du front) et renvoie son titre. */
export async function createProgram(admin, suffix) {
  const program = {
    title: `E2E-${suffix}`,
    programName: `Programme E2E ${suffix}`,
    descriptions: "Créé par un test de bout en bout.",
    grade: "Certificate",
    department: "Informatique",
    faculty: "Sciences",
    employeeCode: "E2E-ADM-001",
  };
  const response = await admin.post("Program/program", { data: program });
  expect(response.status(), await response.text()).toBe(200);
  return program.title;
}
