import { describe, expect, it } from "vitest";
import { GPA_MAX, MENTIONS, gpaOf, isFailure, isPassing, mentionGroup, mentionLabel } from "./mention.util";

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

describe("gpaOf (moyenne cumulative sur 4.3)", () => {
  it("pondérée par les crédits ; un E compte 0 point", () => {
    // (4.3 × 3 + 3.0 × 6 + 0 × 3) / 12 = 2.575
    const gpa = gpaOf([
      { mention: "APlus", credits: 3 },
      { mention: "B", credits: 6 },
      { mention: "E", credits: 3 },
    ]);
    expect(gpa).toBeCloseTo(2.575);
  });

  it("les cours sans mention ne comptent pas ; aucune note : null", () => {
    expect(
      gpaOf([
        { mention: "A", credits: 3 },
        { mention: null, credits: 3 },
      ]),
    ).toBe(4);
    expect(gpaOf([{ mention: "", credits: 3 }])).toBeNull();
    expect(gpaOf(undefined)).toBeNull();
  });

  it("l'échelle va jusqu'à 4.3", () => {
    expect(GPA_MAX).toBe(4.3);
  });
});
