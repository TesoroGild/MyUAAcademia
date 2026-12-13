// @vitest-environment node
import { describe, it, expect, vi, beforeEach } from "vitest";
import axios from "axios";
import { getStudentS, getStudentsS, getStudentsInfosS } from "./user.service";

vi.mock("axios", () => ({ default: { get: vi.fn() } }));

const httpError = (status, data) => ({ response: { status, data } });

beforeEach(() => vi.clearAllMocks());

// Les erreurs de /api/User/* passent par le lecteur commun : statut, code et message arrivent à la page
describe.each([
  ["getStudentS", () => getStudentS("ABCD12345678")],
  ["getStudentsS", () => getStudentsS()],
  ["getStudentsInfosS", () => getStudentsInfosS()],
])("%s — erreurs", (_, call) => {
  it("format commun : garde le statut, le code et le message", async () => {
    axios.get.mockRejectedValue(httpError(403, { success: false, code: "NOT_OWNER", message: "Accès refusé." }));
    expect(await call()).toEqual({ success: false, status: 403, code: "NOT_OWNER", message: "Accès refusé." });
  });

  it("404 avec message", async () => {
    axios.get.mockRejectedValue(httpError(404, { success: false, message: "Étudiant introuvable." }));
    expect(await call()).toMatchObject({ success: false, status: 404, message: "Étudiant introuvable." });
  });

  it("lit encore l'ancien ModelState tant que tous les contrôleurs ne sont pas migrés", async () => {
    axios.get.mockRejectedValue(httpError(400, { "": ["L'étudiant n'existe pas."] }));
    expect((await call()).message).toBe("L'étudiant n'existe pas.");
  });

  it("serveur injoignable", async () => {
    axios.get.mockRejectedValue(new Error("Network Error"));
    expect(await call()).toEqual({ success: false, message: "Impossible de contacter le serveur" });
  });
});
