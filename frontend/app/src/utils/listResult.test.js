import { describe, it, expect } from "vitest";
import { listOrError } from "./listResult.util";

describe("listOrError", () => {
  it("garde la liste reçue", () => {
    expect(listOrError([1, 2])).toEqual({ list: [1, 2], error: null });
  });

  it("un échec donne une liste vide et le message du back", () => {
    expect(listOrError({ success: false, message: "Accès refusé." })).toEqual({ list: [], error: "Accès refusé." });
  });

  it("sans message, le message par défaut", () => {
    expect(listOrError(undefined, "Impossible de charger les salles.").error).toBe("Impossible de charger les salles.");
  });
});
