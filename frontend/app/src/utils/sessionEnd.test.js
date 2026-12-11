import { describe, it, expect, beforeEach } from "vitest";
import { handleRejectedSessionCheck, takeSessionEndMessage, loginPathFor } from "./sessionEnd.util";

const run = (response, pathname = "/adminspace") => handleRejectedSessionCheck(response, pathname);

beforeEach(() => {
  localStorage.clear();
  sessionStorage.clear();
  localStorage.setItem("user", "{}");
  localStorage.setItem("userRole", "Professor");
});

describe("Reconnexion refusée par le back", () => {
  it.each(["ACCOUNT_SUSPENDED", "NO_ACTIVE_CONTRACT"])(
    "%s : déconnexion, page de connexion employé et message",
    (code) => {
      expect(
        run({ success: false, status: 403, code, message: "Votre compte est suspendu. Contactez l'administration." }),
      ).toBe("/login/employee");
      expect(localStorage.getItem("user")).toBeNull();
      expect(takeSessionEndMessage()).toBe("Votre compte est suspendu. Contactez l'administration.");
    },
  );

  it("le message ne se lit qu'une fois", () => {
    run({ code: "NO_ACTIVE_CONTRACT", message: "Aucun contrat." });
    expect(takeSessionEndMessage()).toBe("Aucun contrat.");
    expect(takeSessionEndMessage()).toBeNull();
  });

  it("déjà sur une page de connexion : pas de redirection, mais le message est gardé", () => {
    expect(run({ code: "ACCOUNT_SUSPENDED", message: "Suspendu." }, "/login/employee")).toBeNull();
    expect(takeSessionEndMessage()).toBe("Suspendu.");
  });

  it("session simplement expirée (autre refus) : on oublie l'utilisateur, sans redirection ni message", () => {
    expect(run({ success: false, status: 401 })).toBeNull();
    expect(localStorage.getItem("user")).toBeNull();
    expect(takeSessionEndMessage()).toBeNull();
  });

  it("un étudiant est renvoyé vers sa propre page de connexion", () => {
    expect(loginPathFor("Student")).toBe("/login/user");
    expect(loginPathFor("Director")).toBe("/login/employee");
  });
});
