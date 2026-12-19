import { describe, expect, it } from "vitest";
import { courseStatus, mentionsBySigle } from "./progress.util";

const ctx = (over = {}) => ({
  enrolled: new Set(["INF1070", "INF2120", "MAT1000", "INF3000"]),
  mentions: mentionsBySigle([
    { sigle: "INF1070", mention: "BPlus" },
    { sigle: "MAT1000", mention: "E" },
  ]),
  upcoming: new Set(["INF3000"]),
  ...over,
});

describe("courseStatus", () => {
  it("réussi, échoué, en cours, inscrit (session future) et à prendre", () => {
    expect(courseStatus("INF1070", ctx())).toBe("done");
    expect(courseStatus("MAT1000", ctx())).toBe("failed");
    expect(courseStatus("INF2120", ctx())).toBe("ongoing");
    expect(courseStatus("INF3000", ctx())).toBe("upcoming");
    expect(courseStatus("BIO1000", ctx())).toBe("pending");
  });

  it("un cours échoué puis réinscrit à une session future est « Inscrit »", () => {
    expect(courseStatus("MAT1000", ctx({ upcoming: new Set(["MAT1000"]) }))).toBe("upcoming");
  });
});

describe("mentionsBySigle", () => {
  it("une réussite l'emporte sur un échec du même cours", () => {
    const m = mentionsBySigle([
      { sigle: "MAT1000", mention: "E" },
      { sigle: "MAT1000", mention: "C" },
      { sigle: "INF1070", mention: null },
    ]);
    expect(m.get("MAT1000")).toBe("C");
    expect(m.has("INF1070")).toBe(false);
  });

  it("une réponse qui n'est pas une liste : aucune mention", () => {
    expect(mentionsBySigle(undefined).size).toBe(0);
  });
});
