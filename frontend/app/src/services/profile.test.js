import { describe, it, expect, vi, beforeEach } from "vitest";
import axios from "axios";
import { updateUser } from "./profile.service";

vi.mock("axios");
beforeEach(() => vi.resetAllMocks());

describe("updateUser", () => {
  it("renvoie l'employé à jour", async () => {
    axios.put.mockResolvedValue({ data: { code: "DUPM123", lastName: "Dupond" } });
    expect(await updateUser({ code: "DUPM123", lastName: "Dupond" })).toEqual({
      success: true,
      employee: { code: "DUPM123", lastName: "Dupond" },
    });
  });

  it("garde le code d'un refus du back (403 FORBIDDEN_ROLE)", async () => {
    axios.put.mockRejectedValue({
      response: { status: 403, data: { code: "FORBIDDEN_ROLE", message: "Réservé à l'administration." } },
    });
    expect(await updateUser({ code: "DUPM123" })).toEqual({
      success: false,
      status: 403,
      code: "FORBIDDEN_ROLE",
      message: "Réservé à l'administration.",
    });
  });
});
