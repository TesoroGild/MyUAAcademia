import { describe, it, expect } from "vitest";
import { getMondayOf, isInSession, initialWeekOf, weekBounds } from "./planning.util";
import { getSessionRange, getPlanningSessions, sessionLabel } from "./sessions.util";

const iso = (d) => d.toLocaleDateString("en-CA");
const HIVER_2027 = getSessionRange("Hiver", 2027);

describe("planning — session d'une séance", () => {
  it("même nom ET même année", () => {
    expect(isInSession({ sessionCourse: "Hiver", yearCourse: "2027" }, HIVER_2027)).toBe(true);
    expect(isInSession({ sessionCourse: "Hiver", yearCourse: "2026" }, HIVER_2027)).toBe(false);
    expect(isInSession({ sessionCourse: "Été", yearCourse: "2027" }, HIVER_2027)).toBe(false);
    expect(isInSession({ sessionCourse: "Hiver", yearCourse: 2027 }, HIVER_2027)).toBe(true);
  });
});

describe("planning — semaines", () => {
  it("le lundi de la semaine (dimanche compris)", () => {
    expect(iso(getMondayOf(new Date(2027, 0, 10)))).toBe("2027-01-04");
    expect(iso(getMondayOf(new Date(2027, 0, 6)))).toBe("2027-01-04");
  });

  it("semaine de départ : aujourd'hui dans la session, sinon la première ou la dernière semaine", () => {
    expect(iso(initialWeekOf(HIVER_2027, new Date(2027, 1, 17)))).toBe("2027-02-15");
    expect(iso(initialWeekOf(HIVER_2027, new Date(2026, 11, 3)))).toBe("2027-01-04");
    expect(iso(initialWeekOf(HIVER_2027, new Date(2027, 6, 1)))).toBe(iso(getMondayOf(HIVER_2027.end)));
  });

  it("bornes de navigation : première et dernière semaine de la session", () => {
    const { first, last } = weekBounds(HIVER_2027);
    expect(iso(first)).toBe("2027-01-04");
    expect(last <= HIVER_2027.end).toBe(true);
  });
});

describe("planning du personnel — sessions proposées", () => {
  it("précédente, en cours (ou prochaine) et suivante", () => {
    // 3 déc. 2026 : Automne 2026 est en cours
    expect(getPlanningSessions(new Date(2026, 11, 3)).map(sessionLabel)).toEqual([
      "Été 2026",
      "Automne 2026",
      "Hiver 2027",
    ]);
    // 28 déc. 2026 : vacances, la prochaine est Hiver 2027
    expect(getPlanningSessions(new Date(2026, 11, 28)).map(sessionLabel)).toEqual([
      "Automne 2026",
      "Hiver 2027",
      "Été 2027",
    ]);
  });
});

describe("planning — chevauchement de deux séances", async () => {
  const { overlaps, toMinutes } = await import("./planning.util");
  const slot = (jours, startTime, endTime) => ({ jours, startTime, endTime });

  it("lit 09:30 et 9h30", () => {
    expect(toMinutes("09:30")).toBe(570);
    expect(toMinutes("9h30")).toBe(570);
  });

  it("plages qui se recoupent le même jour", () => {
    expect(overlaps(slot("Lundi", "09:00", "12:00"), slot("Lundi", "10:00", "11:00"))).toBe(true);
    expect(overlaps(slot("Lundi", "09:00", "12:00"), slot("lundi", "11:30", "13:00"))).toBe(true);
  });

  it("bout à bout, ou un autre jour : pas de chevauchement", () => {
    expect(overlaps(slot("Lundi", "09:00", "10:30"), slot("Lundi", "10:30", "12:00"))).toBe(false);
    expect(overlaps(slot("Lundi", "09:00", "12:00"), slot("Mardi", "09:00", "12:00"))).toBe(false);
  });
});
