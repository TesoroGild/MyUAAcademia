import { PROGRAM_STATUS } from "./programStatus.util";

// Programmes que l'étudiant suit en ce moment : inscrit et pas encore diplômé
export const currentPrograms = (programs) =>
  (programs ?? []).filter((p) => p.status === PROGRAM_STATUS.Enrolled && !p.hasFinished);

const sortedUnique = (values) => [...new Set(values.filter(Boolean))].sort((a, b) => a.localeCompare(b, "fr"));

// Options des filtres, tirées de tous les programmes liés (candidatures comprises)
// Les départements se limitent à la faculté choisie, s'il y en a une
export const facultyOptions = (people) => sortedUnique(people.flatMap((s) => (s.programs ?? []).map((p) => p.faculty)));

export const departmentOptions = (people, faculty) =>
  sortedUnique(
    people.flatMap((s) => (s.programs ?? []).filter((p) => !faculty || p.faculty === faculty).map((p) => p.department)),
  );

// Un étudiant correspond s'il a au moins un programme dans la faculté et le département choisis
export const matchesOrg = (student, { faculty, department }) =>
  (!faculty && !department) ||
  (student.programs ?? []).some(
    (p) => (!faculty || p.faculty === faculty) && (!department || p.department === department),
  );
