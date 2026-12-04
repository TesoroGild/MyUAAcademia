import { describe, it, expect } from "vitest";
import { displayPhone, toE164 } from "./phone.util";

describe("phone.util — E.164", () => {
  it("convertit un ancien numéro canadien en E.164", () => {
    expect(toE164("(514) 555-0123")).toBe("+15145550123");
    expect(toE164("514-555-0123")).toBe("+15145550123");
  });

  it("garde un numéro déjà en E.164, quel que soit le pays", () => {
    expect(toE164("+33612345678")).toBe("+33612345678");
  });

  it("renvoie undefined pour une valeur vide ou illisible", () => {
    expect(toE164("")).toBeUndefined();
    expect(toE164(undefined)).toBeUndefined();
    expect(toE164("abc")).toBeUndefined();
  });

  it("affiche un numéro E.164 au format international lisible", () => {
    expect(displayPhone("+15145550123")).toBe("+1 514 555 0123");
  });

  it("affiche telle quelle une ancienne valeur, et rien si vide", () => {
    expect(displayPhone("(514) 555-0123")).toBe("(514) 555-0123");
    expect(displayPhone("")).toBe("");
  });
});
