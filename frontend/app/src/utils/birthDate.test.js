import { describe, it, expect } from "vitest";
import { ageOn, birthDateBounds, validateBirthDate, fromIsoDate, toIsoDate } from "./birthDate.util";

// Nous sommes le 2 décembre 2026
const TODAY = new Date(2026, 11, 2, 15, 30);

describe("birthDate — âge révolu", () => {
  it("compte l'anniversaire du jour, pas celui de demain", () => {
    expect(ageOn(fromIsoDate("2010-12-02"), TODAY)).toBe(16);
    expect(ageOn(fromIsoDate("2010-12-03"), TODAY)).toBe(15);
  });
});

describe("birthDate — 29 février (même règle que le back)", () => {
  it("les années non bissextiles, l'anniversaire compte le 1er mars", () => {
    expect(ageOn(fromIsoDate("2008-02-29"), new Date(2026, 1, 28))).toBe(17);
    expect(ageOn(fromIsoDate("2008-02-29"), new Date(2026, 2, 1))).toBe(18);
  });

  it("employé né un 29 février : refusé le 28 février de ses 18 ans, accepté le 1er mars", () => {
    expect(validateBirthDate("2008-02-29", "employee", new Date(2026, 1, 28))).toBe("L'âge minimum est de 18 ans.");
    expect(validateBirthDate("2008-02-29", "employee", new Date(2026, 2, 1))).toBe(true);
  });
});

describe("birthDate — validation (mêmes bornes que le back)", () => {
  it("refuse une date dans le futur", () => {
    expect(validateBirthDate("2026-12-03", "student", TODAY)).toMatch(/futur/);
  });

  it("étudiant : 16 ans pile accepté, la veille de ses 16 ans refusé", () => {
    expect(validateBirthDate("2010-12-02", "student", TODAY)).toBe(true);
    expect(validateBirthDate("2010-12-03", "student", TODAY)).toBe("L'âge minimum est de 16 ans.");
  });

  it("employé : il faut 18 ans", () => {
    expect(validateBirthDate("2008-12-02", "employee", TODAY)).toBe(true);
    expect(validateBirthDate("2010-12-02", "employee", TODAY)).toBe("L'âge minimum est de 18 ans.");
  });

  it("100 ans révolus acceptés jusqu'à la veille des 101 ans", () => {
    expect(validateBirthDate("1925-12-03", "student", TODAY)).toBe(true);
    expect(validateBirthDate("1925-12-02", "student", TODAY)).toBe("L'âge maximum est de 100 ans.");
  });

  it("une date vide est laissée à la règle « requis »", () => {
    expect(validateBirthDate("", "student", TODAY)).toBe(true);
  });
});

describe("birthDate — bornes du calendrier", () => {
  it("étudiant : du 3 déc. 1925 au 2 déc. 2010", () => {
    const { minDate, maxDate } = birthDateBounds("student", TODAY);
    expect(toIsoDate(minDate)).toBe("1925-12-03");
    expect(toIsoDate(maxDate)).toBe("2010-12-02");
  });

  it("employé : jusqu'au 2 déc. 2008", () => {
    expect(toIsoDate(birthDateBounds("employee", TODAY).maxDate)).toBe("2008-12-02");
  });
});

describe("birthDate — conversion sans décalage de fuseau", () => {
  it("relit la même date qu'elle écrit", () => {
    expect(toIsoDate(fromIsoDate("2001-04-17"))).toBe("2001-04-17");
  });
});

describe("birthDate — 29 février (même règle que le back)", () => {
  it("les années non bissextiles, l'anniversaire compte le 1er mars", () => {
    expect(ageOn(fromIsoDate("2008-02-29"), new Date(2026, 1, 28))).toBe(17);
    expect(ageOn(fromIsoDate("2008-02-29"), new Date(2026, 2, 1))).toBe(18);
  });

  it("employé né un 29 février : refusé le 28 février de ses 18 ans, accepté le 1er mars", () => {
    expect(validateBirthDate("2008-02-29", "employee", new Date(2026, 1, 28))).toBe("L'âge minimum est de 18 ans.");
    expect(validateBirthDate("2008-02-29", "employee", new Date(2026, 2, 1))).toBe(true);
  });
});