import { vi } from "vitest";
import { analyticsPath, analyticsCode, loadAnalytics, trackPageView, resetAnalyticsQueue } from "./analytics.util";

describe("analyticsPath : aucune donnée personnelle dans les chemins", () => {
  it("remplace les codes permanents et codes employés par :id", () => {
    expect(analyticsPath("/admin/student/CHEW7758200122")).toBe("/admin/student/:id");
    expect(analyticsPath("/employee/DUPM123")).toBe("/employee/:id");
    expect(analyticsPath("/employee/emp1")).toBe("/employee/:id");
  });

  it("ne garde jamais la query string ni le fragment", () => {
    expect(analyticsPath("/employee/contracts/assign?emp=DUPM123")).toBe("/employee/contracts/assign");
    expect(analyticsPath("/adminplanning?room=PK-1140#lundi")).toBe("/adminplanning");
  });

  it("garde les segments de route ordinaires", () => {
    expect(analyticsPath("/")).toBe("/");
    expect(analyticsPath("/login/employee")).toBe("/login/employee");
    expect(analyticsPath("/programs/Master/")).toBe("/programs/Master");
  });

  it("remplace aussi les sigles de cours et les UUID", () => {
    expect(analyticsPath("/course/INF1120")).toBe("/course/:id");
    expect(analyticsPath("/file/3f2b6c1e-9a4d-4e2a-8c1f-1b2c3d4e5f60")).toBe("/file/:id");
  });
});

describe("analyticsCode", () => {
  it("ne renvoie le code qu'en production", () => {
    expect(analyticsCode({ PROD: true, VITE_GOATCOUNTER_CODE: "myua-demo" })).toBe("myua-demo");
    expect(analyticsCode({ PROD: false, VITE_GOATCOUNTER_CODE: "myua-demo" })).toBeNull();
    expect(analyticsCode({ PROD: true })).toBeNull();
  });
});

describe("loadAnalytics et trackPageView", () => {
  beforeEach(() => {
    document.head.innerHTML = "";
    delete window.goatcounter;
    resetAnalyticsQueue();
  });

  it("ajoute le script une seule fois, sans comptage automatique", () => {
    loadAnalytics("myua-demo");
    loadAnalytics("myua-demo");
    const scripts = document.querySelectorAll("script[data-goatcounter]");
    expect(scripts).toHaveLength(1);
    expect(scripts[0].dataset.goatcounter).toBe("https://myua-demo.goatcounter.com/count");
    expect(JSON.parse(scripts[0].dataset.goatcounterSettings)).toEqual({ no_onload: true });
    // Version figée et vérifiée par le navigateur (SRI)
    expect(scripts[0].src).toBe("https://gc.zgo.at/count.v5.js");
    expect(scripts[0].integrity).toMatch(/^sha384-/);
    expect(scripts[0].crossOrigin).toBe("anonymous");
  });

  it("n'ajoute rien sans code", () => {
    loadAnalytics(null);
    expect(document.querySelector("script")).toBeNull();
  });

  it("envoie le chemin nettoyé quand le script est prêt", () => {
    window.goatcounter = { count: vi.fn() };
    trackPageView("/admin/student/CHEW7758200122");
    expect(window.goatcounter.count).toHaveBeenCalledWith({ path: "/admin/student/:id" });
  });

  it("met en attente les pages vues avant l'arrivée du script, puis les envoie", () => {
    loadAnalytics("myua-demo");
    trackPageView("/");
    trackPageView("/login/user");
    window.goatcounter = { count: vi.fn() };
    document.querySelector("script[data-goatcounter]").onload();
    expect(window.goatcounter.count.mock.calls.map(([arg]) => arg.path)).toEqual(["/", "/login/user"]);
  });
});
