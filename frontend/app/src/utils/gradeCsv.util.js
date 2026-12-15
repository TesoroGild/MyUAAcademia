// Modèle CSV des notes : un seul format, pensé pour Excel en français.
//   - séparateur point-virgule, encodage UTF-8 avec BOM, fins de ligne \r\n à l'export ;
//   - en-tête « code_permanent;note », puis une ligne par étudiant ;
//   - note de 0 à 100, avec une virgule ou un point décimal (85,5 ou 85.5).
import { isGraded } from "./professorDashboard.util";

export const CSV_HEADER = "code_permanent;note";
const BOM = "\uFEFF";

// Modèle : seulement les étudiants qui n'ont pas encore de note, colonne note vide
export const buildGradeTemplate = (students) =>
  BOM +
  [CSV_HEADER, ...(students ?? []).filter((s) => !isGraded(s)).map((s) => `${s.permanentCode};`)].join("\r\n") +
  "\r\n";

// notes_INF1070_Hiver_2027.csv
export const templateFileName = ({ courseSigle, sessionCourse, yearCourse }) =>
  ["notes", courseSigle, sessionCourse, yearCourse].filter(Boolean).join("_") + ".csv";

// Lecture d'un fichier rempli. knownCodes : codes permanents des étudiants de la séance.
// Renvoie les notes à reporter à l'écran, et ce qui a été ignoré (codes inconnus, lignes illisibles).
export const parseGradeCsv = (text, knownCodes) => {
  const known = new Set([...(knownCodes ?? [])].map((c) => c.toUpperCase()));
  const result = { grades: [], unknown: [], invalid: [] };

  String(text ?? "")
    .replace(/^\uFEFF/, "")
    .split(/\r?\n/)
    .forEach((raw, i) => {
      const line = raw.trim();
      if (!line) return;
      if (i === 0 && line.toLowerCase().startsWith("code_permanent")) return; // en-tête

      const lineNumber = i + 1;
      const parts = line.split(";");
      if (parts.length < 2) return result.invalid.push(lineNumber);

      const code = parts[0].trim().toUpperCase();
      const note = parts[1].trim();
      if (!note) return; // pas de note pour cette ligne
      if (!known.has(code)) return result.unknown.push(code);

      const value = Number(note.replace(",", "."));
      if (!/^\d+([.,]\d+)?$/.test(note) || value > 100) return result.invalid.push(lineNumber);
      result.grades.push({ permanentCode: code, grade: String(value) });
    });

  return result;
};

// Message affiché après l'import
export const importSummary = ({ grades, unknown, invalid }) => {
  const parts = [
    `${grades.length} note${grades.length > 1 ? "s" : ""} reportée${grades.length > 1 ? "s" : ""} à l'écran.`,
  ];
  if (unknown.length) parts.push(`Codes inconnus dans ce cours, ignorés : ${unknown.join(", ")}.`);
  if (invalid.length) parts.push(`Lignes illisibles, ignorées : ${invalid.join(", ")}.`);
  parts.push("Vérifiez, puis enregistrez.");
  return parts.join(" ");
};
