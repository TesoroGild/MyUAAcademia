import { describe, it, expect, vi, beforeEach } from "vitest";
import { createPageShowGuard, createStorageSync } from "./sessionSync.util";

let onLogout, onLogin, sync;

beforeEach(() => {
  localStorage.clear();
  onLogout = vi.fn();
  onLogin = vi.fn();
  sync = createStorageSync({ onLogout, onLogin });
});

describe("Synchronisation de la session entre onglets", () => {
  it("déconnexion dans un autre onglet (localStorage vidé) : oublie l'utilisateur", () => {
    sync({ key: null });
    expect(onLogout).toHaveBeenCalledTimes(1);
    expect(onLogin).not.toHaveBeenCalled();
  });

  it("user supprimé dans un autre onglet : oublie l'utilisateur", () => {
    sync({ key: "user" });
    expect(onLogout).toHaveBeenCalledTimes(1);
  });

  it("connexion dans un autre onglet : reprend le nouvel utilisateur", () => {
    localStorage.setItem("user", JSON.stringify({ permanentCode: "ABCD12345678", userRole: "Student" }));
    sync({ key: "user" });
    expect(onLogin).toHaveBeenCalledWith({ permanentCode: "ABCD12345678", userRole: "Student" });
    expect(onLogout).not.toHaveBeenCalled();
  });

  it("ignore les autres clés (userRole, justLoggedIn...)", () => {
    sync({ key: "justLoggedIn" });
    sync({ key: "userRole" });
    expect(onLogout).not.toHaveBeenCalled();
    expect(onLogin).not.toHaveBeenCalled();
  });

  it("user illisible : oublie l'utilisateur plutôt que de planter", () => {
    localStorage.setItem("user", "{pas du json");
    sync({ key: "user" });
    expect(onLogout).toHaveBeenCalledTimes(1);
  });
});

describe("Retour arrière vers une page gardée en cache par le navigateur", () => {
  const ALICE = { permanentCode: "ALIC12345678", userRole: "Student" };
  const BOB = { code: "emp7", userRole: "Admin" };
  let reload;

  const restore = (shownUser, persisted = true) =>
    createPageShowGuard({ getShownUser: () => shownUser, reload })({ persisted });

  beforeEach(() => {
    reload = vi.fn();
  });

  it("déconnecté depuis : recharge pour ne plus montrer la page", () => {
    restore(ALICE);
    expect(reload).toHaveBeenCalledTimes(1);
  });

  it("quelqu'un d'autre s'est connecté depuis : recharge aussi", () => {
    localStorage.setItem("user", JSON.stringify(BOB));
    restore(ALICE);
    expect(reload).toHaveBeenCalledTimes(1);
  });

  it("même utilisateur toujours connecté : ne recharge pas", () => {
    localStorage.setItem("user", JSON.stringify(ALICE));
    restore(ALICE);
    expect(reload).not.toHaveBeenCalled();
  });

  it("page publique (aucun utilisateur affiché) : ne recharge pas", () => {
    restore(null);
    expect(reload).not.toHaveBeenCalled();
  });

  it("affichage normal, pas sorti du cache : ne recharge pas", () => {
    restore(ALICE, false);
    expect(reload).not.toHaveBeenCalled();
  });

  it("user illisible : recharge plutôt que de garder la page", () => {
    localStorage.setItem("user", "{pas du json");
    restore(ALICE);
    expect(reload).toHaveBeenCalledTimes(1);
  });
});
