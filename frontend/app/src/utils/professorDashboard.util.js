// Tableau de bord professeur : séances d'une session et état des notes.

// Séances du prof pour une session donnée ({ session, year } de sessions.util)
export const coursesOfSession = (courses, { session, year }) =>
  (Array.isArray(courses) ? courses : []).filter(
    (c) => c.sessionCourse === session && String(c.yearCourse) === String(year),
  );

// Une note est « saisie » quand la mention est remplie, comme dans la saisie des notes (« x % saisi »)
export const isGraded = (student) => Boolean(student?.mention?.trim());

// Étudiants et notes manquantes d'une séance ; students = null quand le chargement a échoué
export const gradingStatus = (students) =>
  Array.isArray(students)
    ? { students: students.length, missing: students.filter((s) => !isGraded(s)).length }
    : { students: null, missing: null };

// Totaux des cartes. Une séance en échec rend le total inconnu (null) plutôt que faux.
export const dashboardTotals = (statuses) => {
  const known = statuses.every((s) => s.students !== null);
  return {
    courses: statuses.length,
    students: known ? statuses.reduce((acc, s) => acc + s.students, 0) : null,
    missing: known ? statuses.reduce((acc, s) => acc + s.missing, 0) : null,
  };
};
