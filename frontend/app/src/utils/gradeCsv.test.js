import { describe, it, expect } from "vitest";
import { buildGradeTemplate, importSummary, parseGradeCsv, templateFileName } from "./gradeCsv.util";

const STUDENTS = [
  { permanentCode: "AAAA11111111", mention: "" },
  { permanentCode: "BBBB22222222", mention: "A" },
  { permanentCode: "CCCC33333333" },
];
const CODES = STUDENTS.map((s) => s.permanentCode);

describe("buildGradeTemplate", () => {
  it("BOM, en-tête, point-virgule, \\r\\n, seulement les étudiants sans note", () => {
    expect(buildGradeTemplate(STUDENTS)).toBe("\uFEFFcode_permanent;note\r\nAAAA11111111;\r\nCCCC33333333;\r\n");
  });

  it("tous notés : l'en-tête seul", () => {
    expect(buildGradeTemplate([{ permanentCode: "X", mention: "B" }])).toBe("\uFEFFcode_permanent;note\r\n");
  });
});

describe("templateFileName", () => {
  it("notes_SIGLE_SESSION_ANNÉE.csv", () => {
    expect(templateFileName({ courseSigle: "INF1070", sessionCourse: "Hiver", yearCourse: "2027" })).toBe(
      "notes_INF1070_Hiver_2027.csv",
    );
  });
});

describe("parseGradeCsv", () => {
  it("lit le modèle rempli dans Excel : BOM, en-tête, \\r\\n, virgule ou point décimal", () => {
    const text = "\uFEFFcode_permanent;note\r\nAAAA11111111;85,5\r\nCCCC33333333;72.25\r\n";
    expect(parseGradeCsv(text, CODES)).toEqual({
      grades: [
        { permanentCode: "AAAA11111111", grade: "85.5" },
        { permanentCode: "CCCC33333333", grade: "72.25" },
      ],
      unknown: [],
      invalid: [],
    });
  });

  it("un étudiant déjà noté dans le fichier : sa note est reprise (correction voulue)", () => {
    expect(parseGradeCsv("BBBB22222222;90", CODES).grades).toEqual([{ permanentCode: "BBBB22222222", grade: "90" }]);
  });

  it("ignore les lignes vides et les notes vides, accepte les fins de ligne \\n", () => {
    expect(parseGradeCsv("code_permanent;note\n\nAAAA11111111;\nCCCC33333333;60\n", CODES).grades).toEqual([
      { permanentCode: "CCCC33333333", grade: "60" },
    ]);
  });

  it("codes inconnus dans ce cours : ignorés et signalés", () => {
    expect(parseGradeCsv("ZZZZ99999999;80", CODES).unknown).toEqual(["ZZZZ99999999"]);
  });

  it("lignes illisibles (virgule comme séparateur, note hors bornes ou non numérique) : ignorées et signalées", () => {
    const res = parseGradeCsv("AAAA11111111,80\nAAAA11111111;101\nCCCC33333333;abc\nCCCC33333333;-5", CODES);
    expect(res.grades).toEqual([]);
    expect(res.invalid).toEqual([1, 2, 3, 4]);
  });
});

describe("importSummary", () => {
  it("résume ce qui a été reporté et ignoré", () => {
    expect(importSummary({ grades: [1, 2], unknown: ["ZZZZ99999999"], invalid: [4] })).toBe(
      "2 notes reportées à l'écran. Codes inconnus dans ce cours, ignorés : ZZZZ99999999. Lignes illisibles, ignorées : 4. Vérifiez, puis enregistrez.",
    );
  });
});
