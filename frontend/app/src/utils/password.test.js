import { describe, it, expect } from "vitest";
import {
  MIN_PASSWORD_LENGTH,
  PASSWORD_RULES,
  allPasswordRulesPassed,
  getPasswordStrength,
} from "./password.util";

const rule = (id) => PASSWORD_RULES.find((r) => r.id === id);

describe("passwordRules — règles", () => {
  it("exige au moins 10 caractères", () => {
    expect(MIN_PASSWORD_LENGTH).toBe(10);
    expect(rule("length").test("Abcdef1!x")).toBe(false); // 9
    expect(rule("length").test("Abcdef1!xy")).toBe(true); // 10
  });

  it("détecte l'absence de majuscule, de chiffre et de caractère spécial", () => {
    expect(rule("upper").test("abcdefgh1!")).toBe(false);
    expect(rule("number").test("Abcdefghi!")).toBe(false);
    expect(rule("special").test("Abcdefghi1")).toBe(false);
  });

  it("valide un mot de passe qui respecte toutes les règles", () => {
    expect(allPasswordRulesPassed("Secure123!")).toBe(true);
  });

  it("refuse un ancien mot de passe de 8 caractères pourtant complet", () => {
    expect(allPasswordRulesPassed("Secure1!")).toBe(false);
  });
});

describe("passwordRules — force", () => {
  it.each([
    ["abc", "Faible"],          // aucune règle
    ["abcdefghij", "Faible"],   // longueur seule
    ["Abcdefghij", "Moyen"],    // longueur + majuscule
    ["Abcdefghi1", "Bien"],     // + chiffre
    ["Secure123!", "Fort"],     // toutes
  ])("« %s » → %s", (pwd, label) => {
    expect(getPasswordStrength(pwd).label).toBe(label);
  });
});
