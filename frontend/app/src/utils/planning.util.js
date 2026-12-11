// Outils communs aux plannings (étudiant, professeur, personnel)

export const getMondayOf = (d) => {
  const r = new Date(d);
  const day = r.getDay();
  r.setDate(r.getDate() + (day === 0 ? -6 : 1 - day));
  r.setHours(0, 0, 0, 0);
  return r;
};

export const addDays = (d, n) => {
  const r = new Date(d);
  r.setDate(r.getDate() + n);
  return r;
};

// Une séance appartient à une session précise : même nom ET même année (Hiver 2026 ≠ Hiver 2027)
export const isInSession = (course, session) =>
  Boolean(session) && course.sessionCourse === session.session && String(course.yearCourse) === String(session.year);

// Semaine affichée au départ : celle d'aujourd'hui si on est dans la session, sinon sa première (ou sa dernière)
export const initialWeekOf = (session, today = new Date()) => {
  const day = new Date(Math.min(Math.max(today, session.start), session.end));
  return getMondayOf(day);
};

// Navigation bornée à la session : pas avant sa première semaine, pas après sa dernière
export const weekBounds = (session) => ({ first: getMondayOf(session.start), last: getMondayOf(session.end) });

// "09:30" ou "9h30" → minutes depuis minuit
export const toMinutes = (t) => {
  const [h, m] = String(t ?? "")
    .replace("h", ":")
    .split(":")
    .map(Number);
  return (h || 0) * 60 + (m || 0);
};

// Deux séances se chevauchent : même jour et plages qui se recoupent (début1 < fin2 et début2 < fin1).
// Une séance qui finit à 10:30 ne gêne pas celle qui commence à 10:30 (même règle que le back).
export const overlaps = (a, b) =>
  String(a.jours ?? "").toLowerCase() === String(b.jours ?? "").toLowerCase() &&
  toMinutes(a.startTime) < toMinutes(b.endTime) &&
  toMinutes(b.startTime) < toMinutes(a.endTime);
