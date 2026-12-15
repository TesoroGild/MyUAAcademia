import { describe, it, expect } from "vitest";
import { defaultBillTab, restToPayOf } from "./bill.util";

const TABS = [
  { session: "Automne", year: 2025 },
  { session: "Hiver", year: 2026 },
  { session: "Été", year: 2026 },
];
const CURRENT = { session: "Hiver", year: 2026 };
const bill = (sessionStudy, yearStudy, amountPaid) => ({ sessionStudy, yearStudy, amount: 500, amountPaid });

describe("restToPayOf", () => {
  it("total moins ce qui est déjà payé", () => {
    expect(restToPayOf(bill("Hiver", "2026", 200))).toBe(300);
  });
});

describe("defaultBillTab", () => {
  it("la facture à payer la plus récente, même si c'est la session à venir", () => {
    expect(defaultBillTab(TABS, [bill("Hiver", "2026", 0), bill("Été", "2026", 0)], CURRENT)).toBe(TABS[2]);
  });

  it("une ancienne facture impayée passe avant la session courante payée", () => {
    expect(defaultBillTab(TABS, [bill("Automne", "2025", 100), bill("Hiver", "2026", 500)], CURRENT)).toBe(TABS[0]);
  });

  it("tout est payé, ou pas de facture : la session courante", () => {
    expect(defaultBillTab(TABS, [bill("Été", "2026", 500)], CURRENT)).toBe(TABS[1]);
    expect(defaultBillTab(TABS, [], CURRENT)).toBe(TABS[1]);
  });

  it("une facture hors des onglets n'est pas choisie", () => {
    expect(defaultBillTab(TABS, [bill("Hiver", "2024", 0)], CURRENT)).toBe(TABS[1]);
  });
});
