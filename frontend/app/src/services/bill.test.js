// @vitest-environment node
import { describe, it, expect, vi, beforeEach } from "vitest";
import axios from "axios";
import { payBill } from "./bill.service";

vi.mock("axios", () => ({ default: { put: vi.fn() } }));

beforeEach(() => vi.clearAllMocks());

describe("payBill", () => {
  it("succès : success vaut true (et non l'objet renvoyé), avec le message du back", async () => {
    axios.put.mockResolvedValue({ data: { success: true, message: "Paiement enregistré." } });
    expect(await payBill({})).toEqual({ success: true, message: "Paiement enregistré." });
  });

  it("aucune facture pour la session : garde le statut et le message", async () => {
    axios.put.mockRejectedValue({
      response: { status: 404, data: { success: false, message: "Aucune facture pour cette session et cette année." } },
    });
    expect(await payBill({})).toEqual({
      success: false,
      status: 404,
      code: undefined,
      message: "Aucune facture pour cette session et cette année.",
    });
  });
});
