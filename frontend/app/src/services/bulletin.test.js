// @vitest-environment node
import { describe, it, expect, vi, beforeEach } from "vitest";
import axios from "axios";
import { addNotesS, getStudentBulletinS } from "./bulletin.service";

vi.mock("axios", () => ({ default: { get: vi.fn(), put: vi.fn() } }));

beforeEach(() => vi.clearAllMocks());

describe("getStudentBulletinS", () => {
  it("lit le message du format commun (et non plus title)", async () => {
    axios.get.mockRejectedValue({
      response: { status: 500, data: { success: false, message: "Une erreur inattendue est survenue." } },
    });
    expect(await getStudentBulletinS("X")).toMatchObject({
      success: false,
      status: 500,
      message: "Une erreur inattendue est survenue.",
    });
  });

  it("garde le statut 404 (aucune note encore)", async () => {
    axios.get.mockRejectedValue({ response: { status: 404, data: { success: false, message: "Aucune note." } } });
    expect((await getStudentBulletinS("X")).status).toBe(404);
  });
});

describe("addNotesS", () => {
  it("lot refusé : le message nomme les lignes en cause", async () => {
    axios.put.mockRejectedValue({
      response: {
        status: 404,
        data: {
          success: false,
          message: "Étudiants introuvables : GONE-7. Aucune note n'a été enregistrée.",
          errors: { permanentCodes: ["GONE-7"] },
        },
      },
    });
    expect(await addNotesS([])).toMatchObject({
      success: false,
      status: 404,
      message: "Étudiants introuvables : GONE-7. Aucune note n'a été enregistrée.",
    });
  });
});
