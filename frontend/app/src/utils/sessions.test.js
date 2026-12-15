import { describe, it, expect } from "vitest";
import {
  getSessionRange,
  getSessionCalendar,
  getSessionPhase,
  getSessionAt,
  getUpcomingSessions,
  getCurrentOrNextSession,
  getRegistrationSessions,
  sessionLabel,
  getPreviousSession,
  getRecentSessions,
  getLastStartedSession,
  getBillSessions,
  sessionHeaderLabel,
} from "./sessions.util";
import { getCopyTargets, getCopySources, getStaffRegistrationSessions } from "./sessions.util";

const d = (y, m, day) => new Date(y, m - 1, day);
const ymd = (date) => [date.getFullYear(), date.getMonth() + 1, date.getDate()];

describe("sessions.util — dates sans année codée en dur", () => {
  it("calcule les mêmes jours pour n'importe quelle année", () => {
    expect(ymd(getSessionRange("Hiver", 2026).start)).toEqual([2026, 1, 5]);
    expect(ymd(getSessionRange("Hiver", 2026).end)).toEqual([2026, 4, 27]);
    expect(ymd(getSessionRange("Hiver", 2031).start)).toEqual([2031, 1, 5]);
  });

  it("crée des dates locales (pas de décalage d'un jour selon le fuseau)", () => {
    expect(getSessionRange("Automne", 2026).start.getDate()).toBe(2);
  });

  it("refuse une session inconnue", () => {
    expect(() => getSessionRange("Printemps", 2026)).toThrow();
  });
});

describe("sessions.util — calendrier d'une session (modèle québécois)", () => {
  it("calcule les trois dates limites de Hiver 2027", () => {
    const cal = getSessionCalendar("Hiver", 2027);
    expect(ymd(cal.opensAt)).toEqual([2026, 9, 5]); // 4 mois avant le 5 janvier
    expect(ymd(cal.modificationDeadline)).toEqual([2027, 1, 19]); // 14 jours après le début
    expect(ymd(cal.withdrawalDeadline)).toEqual([2027, 3, 13]); // 60 % de 112 jours ≈ 67 jours
  });

  it.each([
    [d(2026, 9, 4), "notOpen"],
    [d(2026, 9, 5), "registration"], // ouverture
    [d(2027, 1, 19), "registration"], // dernier jour sans frais
    [d(2027, 1, 20), "withdrawal"],
    [d(2027, 3, 13), "withdrawal"], // dernier jour d'abandon
    [d(2027, 3, 14), "locked"],
    [d(2027, 4, 27), "locked"], // dernier jour de la session
    [d(2027, 4, 28), "finished"],
  ])("Hiver 2027 le %s → %s", (date, phase) => {
    expect(getSessionPhase(getSessionCalendar("Hiver", 2027), date)).toBe(phase);
  });
});

describe("sessions.util — sessions ouvertes à l'inscription", () => {
  it("a toujours au moins une session ouverte, tous les jours de l'année", () => {
    for (
      let day = d(2026, 1, 1);
      day <= d(2027, 12, 31);
      day = new Date(day.getFullYear(), day.getMonth(), day.getDate() + 1)
    ) {
      expect(getRegistrationSessions(day).length, day.toDateString()).toBeGreaterThan(0);
    }
  });

  it.each([
    [d(2026, 7, 1), ["Automne 2026"]],
    [d(2026, 9, 10), ["Automne 2026", "Hiver 2027"]], // on modifie encore l'automne, on s'inscrit déjà à l'hiver
    [d(2026, 12, 25), ["Hiver 2027"]], // vacances de Noël : l'hiver de l'année suivante
    [d(2027, 1, 10), ["Hiver 2027", "Été 2027"]],
    [d(2027, 3, 1), ["Été 2027"]],
  ])("%s → %j", (date, expected) => {
    expect(getRegistrationSessions(date).map(sessionLabel)).toEqual(expected);
  });
});

describe("sessions.util — session en cours et à venir", () => {
  it.each([
    [d(2026, 1, 5), "Hiver"],
    [d(2026, 4, 27), "Hiver"],
    [d(2026, 7, 1), "Été"],
    [d(2026, 12, 20), "Automne"],
  ])("%s → %s", (date, session) => {
    expect(getSessionAt(date)).toMatchObject({ session, year: date.getFullYear() });
  });

  it("renvoie null pendant les vacances, et ignore l'heure", () => {
    expect(getSessionAt(d(2026, 4, 30))).toBeNull();
    expect(getSessionAt(new Date(2026, 3, 27, 23, 59))).toMatchObject({ session: "Hiver" });
  });

  it("donne la session suivante pendant les vacances de Noël, l'année d'après", () => {
    expect(getCurrentOrNextSession(d(2026, 12, 25))).toMatchObject({ session: "Hiver", year: 2027 });
  });

  it("enchaîne plusieurs sessions en passant d'une année à l'autre", () => {
    expect(getUpcomingSessions(d(2026, 6, 1), 3).map(sessionLabel)).toEqual(["Automne 2026", "Hiver 2027", "Été 2027"]);
  });
});

describe("sessions.util — sessions précédentes et récentes", () => {
  it("passe d'une année à l'autre en remontant", () => {
    expect(sessionLabel(getPreviousSession({ session: "Hiver", year: 2027 }))).toBe("Automne 2026");
    expect(sessionLabel(getPreviousSession({ session: "Automne", year: 2026 }))).toBe("Été 2026");
  });

  it("donne les 3 dernières sessions, en finissant par la session en cours", () => {
    expect(getRecentSessions(d(2026, 3, 10), 3).map(sessionLabel)).toEqual(["Été 2025", "Automne 2025", "Hiver 2026"]);
  });

  it("pendant les vacances, finit par la prochaine session", () => {
    expect(getRecentSessions(d(2026, 12, 25), 3).map(sessionLabel)).toEqual(["Été 2026", "Automne 2026", "Hiver 2027"]);
  });
});

describe("sessions.util — libellé des tableaux de bord", () => {
  it("affiche la session en cours", () => {
    expect(sessionHeaderLabel(d(2026, 3, 10))).toBe("Session Hiver 2026");
  });

  it("annonce la prochaine session pendant les vacances", () => {
    expect(sessionHeaderLabel(d(2026, 12, 25))).toBe("Prochaine session : Hiver 2027");
  });
});

describe("sessions.util — copie de session", () => {
  const labels = (list) => list.map(sessionLabel);

  it("session d'arrivée : seulement notOpen ou registration, jusqu'à l'année prochaine", () => {
    expect(labels(getCopyTargets(d(2026, 12, 2)))).toEqual(["Hiver 2027", "Été 2027", "Automne 2027"]);
  });

  it("session d'arrivée : une session commencée depuis plus de 14 jours n'est plus proposée", () => {
    expect(labels(getCopyTargets(d(2027, 1, 19)))).toContain("Hiver 2027");
    expect(labels(getCopyTargets(d(2027, 1, 20)))).not.toContain("Hiver 2027");
  });

  it("session d'arrivée : jamais au-delà de l'année prochaine", () => {
    const years = getCopyTargets(d(2026, 6, 1)).map((s) => s.year);
    expect(Math.max(...years)).toBe(2027);
  });

  it("session de départ : les 6 dernières sessions, jusqu'à la courante", () => {
    expect(labels(getCopySources(d(2026, 12, 2)))).toEqual([
      "Hiver 2025",
      "Été 2025",
      "Automne 2025",
      "Hiver 2026",
      "Été 2026",
      "Automne 2026",
    ]);
  });
});

describe("sessions.util — inscription par le personnel", () => {
  it("toutes les sessions non terminées, jusqu'à l'année prochaine", () => {
    expect(getStaffRegistrationSessions(d(2026, 12, 2)).map(sessionLabel)).toEqual([
      "Automne 2026",
      "Hiver 2027",
      "Été 2027",
      "Automne 2027",
    ]);
  });

  it("une session n'est plus proposée le lendemain de sa fin", () => {
    expect(getStaffRegistrationSessions(d(2026, 12, 20)).map(sessionLabel)).toContain("Automne 2026");
    expect(getStaffRegistrationSessions(d(2026, 12, 21)).map(sessionLabel)).not.toContain("Automne 2026");
  });
});

describe("sessions.util — onglets des factures", () => {
  const labels = (d) => getBillSessions(d).map(sessionLabel);

  it("pendant une session : ajoute la session déjà ouverte à l'inscription", () => {
    expect(labels(new Date(2026, 2, 10))).toEqual(["Automne 2025", "Hiver 2026", "Été 2026"]);
  });

  it("en décembre : Hiver de l'année suivante est déjà là", () => {
    expect(labels(new Date(2026, 11, 15))).toEqual(["Été 2026", "Automne 2026", "Hiver 2027"]);
  });

  it("sans doublon quand la session ouverte est aussi la prochaine", () => {
    expect(labels(new Date(2026, 6, 1))).toEqual(["Hiver 2026", "Été 2026", "Automne 2026"]);
  });
});

describe("sessions.util — dernière session commencée (tableau de bord prof)", () => {
  it("pendant une session : la session en cours", () => {
    expect(sessionLabel(getLastStartedSession(new Date(2026, 11, 15)))).toBe("Automne 2026");
  });

  it("pendant les vacances : la session qui vient de finir, pas la suivante", () => {
    expect(sessionLabel(getLastStartedSession(new Date(2026, 11, 28)))).toBe("Automne 2026");
    expect(sessionLabel(getLastStartedSession(new Date(2027, 0, 2)))).toBe("Automne 2026");
  });
});
