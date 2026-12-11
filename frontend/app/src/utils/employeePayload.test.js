import { describe, it, expect } from "vitest";
import { buildEmployeePayload } from "./employeePayload.util";

const CONTRACT = { code: "C1", jobTitle: "Professeure" };
const FORM = {
  firstname: "Marie",
  lastname: "Dupont",
  realStartingDate: "2027-01-05",
  realEndDate: "",
  realSalary: "78000",
};

describe("Création d'employé — corps envoyé au back", () => {
  it("fin réelle vide : contrat sans date de fin (null), jamais omise", () => {
    const payload = buildEmployeePayload(FORM, CONTRACT);
    expect(payload).toHaveProperty("realEndDate", null);
    expect(JSON.parse(JSON.stringify(payload)).realEndDate).toBeNull();
  });

  it("fin réelle renseignée : envoyée telle quelle", () => {
    expect(buildEmployeePayload({ ...FORM, realEndDate: "2027-12-20" }, CONTRACT).realEndDate).toBe("2027-12-20");
  });

  it("envoie le poste choisi, sans createdByCode (le back prend l'appelant)", () => {
    const payload = buildEmployeePayload({ ...FORM, createdByCode: "ADM" }, CONTRACT);
    expect(payload).toMatchObject({ contractCode: "C1", jobTitle: "Professeure", realStartingDate: "2027-01-05" });
    expect(payload).not.toHaveProperty("createdByCode");
  });
});
