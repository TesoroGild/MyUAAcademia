import { describe, it, expect } from "vitest";
import { todayInputValue, validateBooking } from "./roomBooking.util";

const NOW = new Date(2026, 11, 15, 10, 0);
const OK = { date: "2026-12-15", start: "09:00", end: "11:00", reason: "Examen" };

describe("validateBooking", () => {
  it("une demande complète pour aujourd'hui est valide", () => {
    expect(validateBooking(OK, NOW)).toEqual({});
  });

  it("refuse une date passée", () => {
    expect(validateBooking({ ...OK, date: "2026-12-14" }, NOW)).toEqual({ date: "La date est déjà passée." });
  });

  it("refuse une fin avant ou égale au début", () => {
    expect(validateBooking({ ...OK, end: "09:00" }, NOW)).toEqual({ end: "La fin doit être après le début." });
    expect(validateBooking({ ...OK, end: "08:30" }, NOW).end).toBe("La fin doit être après le début.");
  });

  it("champs vides : un message par champ", () => {
    expect(Object.keys(validateBooking({}, NOW)).sort()).toEqual(["date", "end", "reason", "start"]);
  });
});

describe("todayInputValue", () => {
  it("AAAA-MM-JJ en heure locale", () => {
    expect(todayInputValue(new Date(2027, 0, 5, 23, 59))).toBe("2027-01-05");
  });
});
