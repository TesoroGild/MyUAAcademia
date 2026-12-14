import { describe, it, expect } from "vitest";
import { rejectedCodesOf } from "./gradeBatch.util";

describe("rejectedCodesOf — lignes refusées d'un lot de notes", () => {
  it("étudiants inconnus : errors.permanentCodes", () => {
    expect([...rejectedCodesOf({ permanentCodes: ["GONE-7", "GONE-8"] })]).toEqual(["GONE-7", "GONE-8"]);
  });

  it("étudiants non inscrits au cours : errors.bulletins, au format « CODE (SIGLE) »", () => {
    expect([...rejectedCodesOf({ bulletins: ["CHEW7758200122 (INF1070)"] })]).toEqual(["CHEW7758200122"]);
  });

  it("pas de détail : aucune ligne surlignée", () => {
    expect(rejectedCodesOf(undefined).size).toBe(0);
  });
});
