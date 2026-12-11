import { describe, it, expect } from "vitest";
import { assignmentStatus, canEndAssignment, fmtIsoDate, periodLabel } from "./assignment.util";

describe("assignment — statut et période", () => {
  it("traduit les 4 statuts du back", () => {
    expect(["Upcoming", "Active", "Grace", "Ended"].map((s) => assignmentStatus(s).label)).toEqual([
      "À venir",
      "En poste",
      "Délai de grâce",
      "Terminé",
    ]);
  });

  it("seules une attribution à venir ou en cours peuvent être terminées", () => {
    expect(canEndAssignment({ status: "Upcoming" })).toBe(true);
    expect(canEndAssignment({ status: "Active" })).toBe(true);
    expect(canEndAssignment({ status: "Grace" })).toBe(false);
    expect(canEndAssignment({ status: "Ended" })).toBe(false);
  });

  it("affiche la date sans décalage de fuseau, et « sans date de fin »", () => {
    expect(fmtIsoDate("2027-01-05")).toMatch(/^5 janv\.? 2027$/);
    expect(periodLabel({ realStartingDate: "2027-01-05", realEndDate: null })).toMatch(/→ sans date de fin$/);
  });
});

describe("assignment — contrat en cours et prochain", () => {
  it("en cours : en poste d'abord, sinon en grâce ; prochain : le plus proche à venir", async () => {
    const { currentAndNext } = await import("./assignment.util");
    const list = [
      { contractCode: "OLD", status: "Grace" },
      { contractCode: "NOW", status: "Active" },
      { contractCode: "LATER", status: "Upcoming", realStartingDate: "2027-09-01" },
      { contractCode: "SOON", status: "Upcoming", realStartingDate: "2027-01-05" },
    ];
    const { current, next } = currentAndNext(list);
    expect(current.contractCode).toBe("NOW");
    expect(next.contractCode).toBe("SOON");
    expect(currentAndNext([{ contractCode: "OLD", status: "Grace" }]).current.contractCode).toBe("OLD");
    expect(currentAndNext([])).toEqual({ current: null, next: null });
  });
});
