import { describe, it, expect } from "vitest";
import { LEGAL_STATUS_OPTIONS, legalStatusLabel, sexeLabel } from "./identity.util";

describe("identity — libellés", () => {
  it("les clés du statut légal sont celles de l'enum du back", () => {
    expect(LEGAL_STATUS_OPTIONS.map((o) => o.value)).toEqual([
      "Citizen",
      "PermanentResident",
      "WorkPermit",
      "StudyPermit",
    ]);
  });

  it("traduit le statut légal et le sexe", () => {
    expect(legalStatusLabel("StudyPermit")).toBe("Permis d'études");
    expect(sexeLabel("F")).toBe("Féminin");
  });

  it("une valeur inconnue s'affiche telle quelle, une valeur absente donne une chaîne vide", () => {
    expect(legalStatusLabel("Autre")).toBe("Autre");
    expect(sexeLabel(undefined)).toBe("");
  });
});
