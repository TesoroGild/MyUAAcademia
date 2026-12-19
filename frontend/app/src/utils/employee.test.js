import { describe, expect, it } from "vitest";
import { contractBadgeOf, formatStartDate, matchesStatus, positionOf, statusOf } from "./employee.util";

const emp = (over = {}) => ({ userRole: "Professor", isOnDuty: true, hasAccess: true, isSuspended: false, ...over });

describe("statusOf / matchesStatus", () => {
  it("statuts calculés par le back", () => {
    expect(statusOf(emp()).label).toBe("En poste");
    expect(statusOf(emp({ isOnDuty: false })).label).toBe("Fin de contrat");
    expect(statusOf(emp({ isOnDuty: false, hasAccess: false })).label).toBe("Hors poste");
    expect(statusOf(emp({ isSuspended: true })).label).toBe("Suspendu");
    expect(statusOf(emp({ userRole: "Admin" })).label).toBe("Compte institutionnel");
  });

  it("« Actifs » : en poste, fin de contrat et compte admin ; pas les suspendus ni les hors poste", () => {
    expect(matchesStatus(emp(), "active")).toBe(true);
    expect(matchesStatus(emp({ isOnDuty: false }), "active")).toBe(true);
    expect(matchesStatus(emp({ userRole: "Admin" }), "active")).toBe(true);
    expect(matchesStatus(emp({ isSuspended: true }), "active")).toBe(false);
    expect(matchesStatus(emp({ isOnDuty: false, hasAccess: false }), "active")).toBe(false);
    expect(matchesStatus(emp({ isSuspended: true }), "all")).toBe(true);
  });
});

describe("poste en cours", () => {
  it("type d'offre · temps de travail, avec des libellés français", () => {
    expect(contractBadgeOf({ typeOfOffer: "FixedTerm", typeOfEmployment: "PartTime" })).toBe(
      "Durée déterminée · Temps partiel",
    );
    expect(contractBadgeOf({ typeOfOffer: "Internship", typeOfEmployment: null })).toBe("Stage");
    expect(contractBadgeOf({ typeOfOffer: null, typeOfEmployment: null })).toBeNull();
  });

  it("poste | département ; sans poste : null", () => {
    expect(positionOf({ job: "Professeure", department: "Informatique" })).toBe("Professeure | Informatique");
    expect(positionOf({ job: "Professeure", department: null })).toBe("Professeure");
    expect(positionOf({ job: null, department: null })).toBeNull();
  });

  it("date de début lue en date locale", () => {
    expect(formatStartDate("2024-08-15")).toBe("15 août 2024");
    expect(formatStartDate("2025-01-01")).toBe("1 janv. 2025");
    expect(formatStartDate(null)).toBeNull();
    expect(formatStartDate("15/08/2024")).toBeNull();
  });
});
