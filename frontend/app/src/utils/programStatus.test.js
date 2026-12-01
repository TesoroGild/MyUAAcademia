import { describe, it, expect } from "vitest";
import { PROGRAM_STATUS as S, getDossierStatus } from "./programStatus.util";

const apps = (...statuses) => statuses.map((status, i) => ({ title: `P${i}`, status }));

describe("getDossierStatus — statut dérivé du dossier", () => {
  it("à traiter dès qu'une candidature est en attente", () => {
    expect(getDossierStatus(apps(S.Accepted, S.Pending))).toBe("toProcess");
    expect(getDossierStatus(apps(S.Refused, S.Pending))).toBe("toProcess");
  });

  it("refusé seulement si toutes les candidatures sont refusées", () => {
    expect(getDossierStatus(apps(S.Refused, S.Refused))).toBe("refused");
  });

  it("admis dans les autres cas", () => {
    expect(getDossierStatus(apps(S.Accepted))).toBe("admitted");
    expect(getDossierStatus(apps(S.Enrolled, S.Refused))).toBe("admitted");
    expect(getDossierStatus(apps(S.Declined, S.Refused))).toBe("admitted");
  });

  it("aucun statut sans candidature", () => {
    expect(getDossierStatus([])).toBeNull();
    expect(getDossierStatus()).toBeNull();
  });
});
