import { describe, it, expect } from "vitest";
import { APPLICATION_FEE, applicationTotal } from "./fees.util";

describe("fees — frais de dossier", () => {
  it("coûte 120 $ par candidature", () => {
    expect(APPLICATION_FEE).toBe(120);
  });

  it.each([
    [0, 0],     // admission sans programme : gratuite, pas d'étape de paiement
    [1, 120],
    [3, 360],   // maximum autorisé
  ])("%i programme(s) → %i $", (count, total) => {
    expect(applicationTotal(count)).toBe(total);
  });
});
