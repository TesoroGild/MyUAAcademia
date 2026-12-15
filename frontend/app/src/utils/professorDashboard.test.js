import { describe, it, expect } from "vitest";
import { coursesOfSession, dashboardTotals, gradingStatus, isGraded } from "./professorDashboard.util";

const COURSES = [
  { id: 1, sessionCourse: "Hiver", yearCourse: "2027" },
  { id: 2, sessionCourse: "Hiver", yearCourse: 2027 },
  { id: 3, sessionCourse: "Automne", yearCourse: "2026" },
  { id: 4, sessionCourse: "Hiver", yearCourse: "2026" },
];

describe("coursesOfSession", () => {
  it("garde les séances de la session ET de l'année (texte ou nombre)", () => {
    expect(coursesOfSession(COURSES, { session: "Hiver", year: 2027 }).map((c) => c.id)).toEqual([1, 2]);
  });

  it("liste absente : aucune séance", () => {
    expect(coursesOfSession(undefined, { session: "Hiver", year: 2027 })).toEqual([]);
    expect(coursesOfSession({ message: "ok" }, { session: "Hiver", year: 2027 })).toEqual([]);
  });
});

describe("gradingStatus / isGraded", () => {
  it("une note est saisie quand la mention est remplie", () => {
    expect(isGraded({ mention: "A" })).toBe(true);
    expect(isGraded({ grade: 0, mention: "" })).toBe(false);
    expect(isGraded({ grade: 85, mention: null })).toBe(false);
  });

  it("compte les étudiants et les notes manquantes", () => {
    expect(gradingStatus([{ mention: "A" }, { mention: "" }, {}])).toEqual({ students: 3, missing: 2 });
  });

  it("chargement en échec : inconnu", () => {
    expect(gradingStatus(null)).toEqual({ students: null, missing: null });
  });
});

describe("dashboardTotals", () => {
  it("additionne les séances", () => {
    expect(
      dashboardTotals([
        { students: 3, missing: 1 },
        { students: 2, missing: 2 },
      ]),
    ).toEqual({ courses: 2, students: 5, missing: 3 });
  });

  it("une séance en échec rend les totaux inconnus plutôt que faux", () => {
    expect(
      dashboardTotals([
        { students: 3, missing: 1 },
        { students: null, missing: null },
      ]),
    ).toEqual({ courses: 2, students: null, missing: null });
  });
});
