import { describe, expect, it } from "vitest";
import { MENTIONS, isFailure, isPassing, mentionGroup, mentionLabel } from "./mention.util";

describe("mention.util", () => {
  it("les 13 valeurs de l'énumération du back, dans l'ordre", () => {
    expect(MENTIONS.map((m) => m.value)).toEqual([
      "APlus",
      "A",
      "AMinus",
      "BPlus",
      "B",
      "BMinus",
      "CPlus",
      "C",
      "CMinus",
      "DPlus",
      "D",
      "DMinus",
      "E",
    ]);
  });

  it("affiche la mention lisible", () => {
    expect(mentionLabel("APlus")).toBe("A+");
    expect(mentionLabel("DMinus")).toBe("D-");
    expect(mentionLabel("E")).toBe("E");
    expect(mentionLabel(null)).toBe("");
    expect(mentionLabel("Inconnue")).toBe("Inconnue");
  });

  it("E est un échec ; toute autre mention connue est réussie", () => {
    expect(isFailure("E")).toBe(true);
    expect(isPassing("E")).toBe(false);
    expect(isPassing("DMinus")).toBe(true);
    expect(isPassing(null)).toBe(false);
    expect(isPassing("A+")).toBe(false); // l'ancien format n'est pas une valeur du back
  });

  it("famille de la mention", () => {
    expect(mentionGroup("BMinus")).toBe("B");
    expect(mentionGroup("E")).toBe("E");
    expect(mentionGroup(undefined)).toBeNull();
  });
});
