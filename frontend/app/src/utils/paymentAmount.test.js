import { describe, it, expect } from "vitest";
import { parsePaymentAmount } from "./paymentAmount.util";

describe("parsePaymentAmount", () => {
  it("accepte un montant entier, avec virgule ou point décimal", () => {
    expect(parsePaymentAmount("250", 800).value).toBe(250);
    expect(parsePaymentAmount("250,5", 800).value).toBe(250.5);
    expect(parsePaymentAmount(" 250.50 ", 800).value).toBe(250.5);
  });

  it("accepte le solde dû en entier", () => {
    expect(parsePaymentAmount("800", 800)).toEqual({ value: 800, error: null });
    expect(parsePaymentAmount("0,30", 0.3).value).toBe(0.3);
  });

  it("refuse un montant vide, nul ou mal écrit", () => {
    expect(parsePaymentAmount("", 800).error).toBe("Indiquez un montant.");
    expect(parsePaymentAmount("0", 800).error).toBe("Le montant doit être supérieur à 0.");
    expect(parsePaymentAmount("-5", 800).error).toBe("Montant invalide (ex. 250,50).");
    expect(parsePaymentAmount("12,345", 800).error).toBe("Montant invalide (ex. 250,50).");
    expect(parsePaymentAmount("abc", 800).error).toBe("Montant invalide (ex. 250,50).");
  });

  it("refuse plus que le solde dû", () => {
    expect(parsePaymentAmount("800,01", 800).error).toBe("Le montant ne peut pas dépasser le solde dû (800.00 $).");
  });
});
