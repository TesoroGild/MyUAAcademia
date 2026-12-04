import { describe, it, expect } from "vitest";
import { GRANTED_ROLE_OPTIONS, grantedRoleLabel } from "./roles.util";

describe("roles — rôle donné par un poste", () => {
  it("ne propose jamais Admin ni Student (règle du back)", () => {
    const values = GRANTED_ROLE_OPTIONS.map((o) => o.value);
    expect(values).toEqual(["Professor", "Director", "Secretary", "Cashier"]);
  });

  it("traduit le rôle, et laisse une valeur inconnue telle quelle", () => {
    expect(grantedRoleLabel("Director")).toBe("Direction");
    expect(grantedRoleLabel("Autre")).toBe("Autre");
    expect(grantedRoleLabel(undefined)).toBe("");
  });
});
