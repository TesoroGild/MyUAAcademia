import { describe, it, expect, vi, beforeEach } from "vitest";
import { createErrorHandler } from "./setupAxios.util";

const error = (status, { url = "/User/students", code } = {}) => ({
  response: { status, data: code ? { code } : {} },
  config: { url },
});

let assign;
const handler = (pathname = "/studentspace") => createErrorHandler({ assign, getPathname: () => pathname });

beforeEach(() => {
  assign = vi.fn();
  localStorage.clear();
});

describe("Intercepteur axios — 401 (session expirée)", () => {
  it("vide la session et renvoie un étudiant vers sa page de connexion", async () => {
    localStorage.setItem("user", "{}");
    localStorage.setItem("userRole", "Student");
    await expect(handler()(error(401))).rejects.toBeTruthy();
    expect(localStorage.getItem("user")).toBeNull();
    expect(assign).toHaveBeenCalledWith("/login/user");
  });

  it("renvoie un employé vers la connexion employé", async () => {
    localStorage.setItem("user", "{}");
    localStorage.setItem("userRole", "Admin");
    await expect(handler("/adminspace")(error(401))).rejects.toBeTruthy();
    expect(assign).toHaveBeenCalledWith("/login/employee");
  });

  it("ne fait rien pour un mauvais mot de passe (appel de connexion)", async () => {
    localStorage.setItem("user", "{}");
    await expect(handler()(error(401, { url: "/Auth/login2" }))).rejects.toBeTruthy();
    expect(assign).not.toHaveBeenCalled();
    expect(localStorage.getItem("user")).toBe("{}");
  });

  it("ne fait rien pour un visiteur non connecté", async () => {
    await expect(handler()(error(401))).rejects.toBeTruthy();
    expect(assign).not.toHaveBeenCalled();
  });
});

describe("Intercepteur axios — 403 et autres", () => {
  it("PHASE_NOT_ACTIVE renvoie vers Mes candidatures", async () => {
    await expect(handler("/studentspace")(error(403, { code: "PHASE_NOT_ACTIVE" }))).rejects.toBeTruthy();
    expect(assign).toHaveBeenCalledWith("/applications");
  });

  it("PHASE_NOT_ACTIVE ne boucle pas si on est déjà sur Mes candidatures", async () => {
    await expect(handler("/applications/apply")(error(403, { code: "PHASE_NOT_ACTIVE" }))).rejects.toBeTruthy();
    expect(assign).not.toHaveBeenCalled();
  });

  it("DEMO_ACCOUNT déclenche la bannière, sans redirection", async () => {
    const listener = vi.fn();
    window.addEventListener("demo-blocked", listener);
    await expect(handler()(error(403, { code: "DEMO_ACCOUNT" }))).rejects.toBeTruthy();
    expect(listener).toHaveBeenCalledTimes(1);
    expect(assign).not.toHaveBeenCalled();
    window.removeEventListener("demo-blocked", listener);
  });

  it("laisse passer les autres erreurs (403 NOT_OWNER, 429) sans rien faire", async () => {
    localStorage.setItem("user", "{}");
    await expect(handler()(error(403, { code: "NOT_OWNER" }))).rejects.toBeTruthy();
    await expect(handler()(error(429, { code: "RATE_LIMITED" }))).rejects.toBeTruthy();
    expect(assign).not.toHaveBeenCalled();
    expect(localStorage.getItem("user")).toBe("{}");
  });

  it.each(["NOT_OWNER", "FORBIDDEN_ROLE"])("un 403 %s ne déconnecte jamais", async (code) => {
    localStorage.setItem("user", "{}");
    localStorage.setItem("userRole", "Student");
    await expect(handler()(error(403, { code }))).rejects.toBeTruthy();
    expect(assign).not.toHaveBeenCalled();
    expect(localStorage.getItem("user")).toBe("{}");
    expect(localStorage.getItem("userRole")).toBe("Student");
  });

  it("ne redirige pas pour la vérification de session au démarrage", async () => {
    localStorage.setItem("user", "{}");
    await expect(handler("/")(error(401, { url: "/Auth/reconnect" }))).rejects.toBeTruthy();
    expect(assign).not.toHaveBeenCalled();
    expect(localStorage.getItem("user")).toBe("{}");
  });
});
