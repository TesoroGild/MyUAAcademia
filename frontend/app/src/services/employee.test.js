import { describe, it, expect, vi, beforeEach } from "vitest";
import axios from "axios";
import {
  suspendEmployeeS,
  getAssignmentsS,
  assignContractS,
  endAssignmentS,
  getEmployeeS,
  getEmployeesS,
} from "./employee.service";

vi.mock("axios");
beforeEach(() => vi.resetAllMocks());

describe("suspendEmployeeS", () => {
  it("envoie le code et l'état voulu à PUT /Employee/suspend, renvoie l'employé à jour", async () => {
    axios.put.mockResolvedValue({ data: { code: "E1", isSuspended: true } });
    const res = await suspendEmployeeS("E1", true);
    expect(axios.put).toHaveBeenCalledWith(
      expect.stringMatching(/\/Employee\/suspend$/),
      { code: "E1", isSuspended: true },
      { withCredentials: true },
    );
    expect(res).toEqual({ success: true, employee: { code: "E1", isSuspended: true } });
  });

  it("garde le code d'un refus du back", async () => {
    axios.put.mockRejectedValue({ response: { status: 403, data: { code: "FORBIDDEN_ROLE", message: "Refusé." } } });
    expect(await suspendEmployeeS("ADM", true)).toEqual({
      success: false,
      status: 403,
      code: "FORBIDDEN_ROLE",
      message: "Refusé.",
    });
  });
});

describe("attributions", () => {
  it("liste toutes les attributions, ou celles d'un employé", async () => {
    axios.get.mockResolvedValue({ data: [{ empCode: "E1" }] });
    expect(await getAssignmentsS()).toEqual({ success: true, assignments: [{ empCode: "E1" }] });
    expect(axios.get).toHaveBeenLastCalledWith(expect.stringMatching(/\/Employee\/contracts$/), {
      withCredentials: true,
    });
    await getAssignmentsS("E1");
    expect(axios.get).toHaveBeenLastCalledWith(expect.stringMatching(/\/Employee\/E1\/contracts$/), {
      withCredentials: true,
    });
  });

  it("attribue un contrat et garde le code d'un chevauchement", async () => {
    const body = { contractCode: "C1", realStartingDate: "2027-01-05", realSalary: "78000" };
    axios.post.mockResolvedValue({ data: { empCode: "E1", contractCode: "C1", status: "Upcoming" } });
    expect(await assignContractS("E1", body)).toEqual({
      success: true,
      assignment: { empCode: "E1", contractCode: "C1", status: "Upcoming" },
    });
    expect(axios.post).toHaveBeenCalledWith(expect.stringMatching(/\/Employee\/E1\/contracts$/), body, {
      withCredentials: true,
    });

    axios.post.mockRejectedValue({
      response: { status: 409, data: { code: "CONTRACT_OVERLAP", message: "Chevauchement." } },
    });
    expect(await assignContractS("E1", body)).toMatchObject({ success: false, status: 409, code: "CONTRACT_OVERLAP" });
  });

  it("termine une attribution", async () => {
    axios.put.mockResolvedValue({ data: { contractCode: "C1", realEndDate: "2027-03-31" } });
    const res = await endAssignmentS("E1", "C1", "2027-03-31");
    expect(axios.put).toHaveBeenCalledWith(
      expect.stringMatching(/\/Employee\/E1\/contracts\/C1\/end$/),
      { realEndDate: "2027-03-31" },
      { withCredentials: true },
    );
    expect(res).toEqual({ success: true, assignment: { contractCode: "C1", realEndDate: "2027-03-31" } });
  });
});

// Les erreurs de lecture passent par le lecteur commun : statut, code et message arrivent à la page
describe.each([
  ["getEmployeeS", () => getEmployeeS("E1")],
  ["getEmployeesS", () => getEmployeesS()],
])("%s — erreurs", (_, call) => {
  it("format commun : garde le statut, le code et le message", async () => {
    axios.get.mockRejectedValue({
      response: { status: 403, data: { success: false, code: "NOT_OWNER", message: "Accès refusé." } },
    });
    expect(await call()).toEqual({ success: false, status: 403, code: "NOT_OWNER", message: "Accès refusé." });
  });

  it("lit encore l'ancien ModelState tant que tous les contrôleurs ne sont pas migrés", async () => {
    axios.get.mockRejectedValue({ response: { status: 404, data: { "": ["L'employé n'existe pas."] } } });
    expect((await call()).message).toBe("L'employé n'existe pas.");
  });

  it("serveur injoignable", async () => {
    axios.get.mockRejectedValue(new Error("Network Error"));
    expect(await call()).toEqual({ success: false, message: "Impossible de contacter le serveur" });
  });
});
