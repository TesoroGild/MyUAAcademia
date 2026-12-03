import { describe, it, expect, vi, beforeEach } from "vitest";
import axios from "axios";
import { suspendEmployeeS } from "./employee.service";

vi.mock("axios");
beforeEach(() => vi.resetAllMocks());

describe("suspendEmployeeS", () => {
  it("envoie le code et l'état voulu à PUT /Employee/suspend, renvoie l'employé à jour", async () => {
    axios.put.mockResolvedValue({ data: { code: "E1", isSuspended: true } });
    const res = await suspendEmployeeS("E1", true);
    expect(axios.put).toHaveBeenCalledWith(expect.stringMatching(/\/Employee\/suspend$/), { code: "E1", isSuspended: true }, { withCredentials: true });
    expect(res).toEqual({ success: true, employee: { code: "E1", isSuspended: true } });
  });

  it("garde le code d'un refus du back", async () => {
    axios.put.mockRejectedValue({ response: { status: 403, data: { code: "FORBIDDEN_ROLE", message: "Refusé." } } });
    expect(await suspendEmployeeS("ADM", true)).toEqual({ success: false, status: 403, code: "FORBIDDEN_ROLE", message: "Refusé." });
  });
});
