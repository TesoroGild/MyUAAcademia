// Sessions universitaires (modèle québécois) : mêmes dates chaque année, seule l'année change.
// Mois de 1 à 12 (lisible), convertis en Date locale uniquement au calcul.
export const SESSIONS = [
  { key: "Hiver", start: { month: 1, day: 5 }, end: { month: 4, day: 27 } },
  { key: "Été", start: { month: 5, day: 2 }, end: { month: 8, day: 15 } },
  { key: "Automne", start: { month: 9, day: 2 }, end: { month: 12, day: 20 } },
];

// ── Règles du calendrier d'une session ───────────────────────────────────────
// Ouverture des inscriptions : 4 mois avant le début (toujours au moins une session ouverte)
export const REGISTRATION_OPENS_MONTHS_BEFORE = 4;
// Fin des inscriptions, modifications et annulations sans frais : 14 jours après le début
export const MODIFICATION_DEADLINE_DAYS = 14;
// Date limite d'abandon (cours facturé, mention au relevé) : à 60 % de la durée de la session
export const WITHDRAWAL_DEADLINE_RATIO = 0.6;

const DAY_MS = 24 * 60 * 60 * 1000;

// new Date(année, mois, jour) crée une date LOCALE.
// new Date("2026-01-05") serait minuit UTC, donc le 4 janvier au soir à Toronto.
const toDate = ({ month, day }, year) => new Date(year, month - 1, day);
const startOfDay = (d) => new Date(d.getFullYear(), d.getMonth(), d.getDate());
const addDays = (d, days) => new Date(d.getFullYear(), d.getMonth(), d.getDate() + days);
const addMonths = (d, months) => new Date(d.getFullYear(), d.getMonth() + months, d.getDate());
const daysBetween = (a, b) => Math.round((startOfDay(b) - startOfDay(a)) / DAY_MS);

// Dates d'une session pour une année donnée : { session, year, start, end } (end inclus)
export const getSessionRange = (key, year) => {
  const s = SESSIONS.find((x) => x.key === key);
  if (!s) throw new Error(`Session inconnue : ${key}`);
  return { session: key, year, start: toDate(s.start, year), end: toDate(s.end, year) };
};

// Calendrier complet d'une session : dates de la session + les trois dates limites (toutes incluses)
export const getSessionCalendar = (key, year) => {
  const range = getSessionRange(key, year);
  return {
    ...range,
    opensAt: addMonths(range.start, -REGISTRATION_OPENS_MONTHS_BEFORE),
    modificationDeadline: addDays(range.start, MODIFICATION_DEADLINE_DAYS),
    withdrawalDeadline: addDays(
      range.start,
      Math.round(daysBetween(range.start, range.end) * WITHDRAWAL_DEADLINE_RATIO),
    ),
  };
};

// Où en est une session à cette date :
// "notOpen"      : inscriptions pas encore ouvertes
// "registration" : inscription, modification et annulation sans frais
// "withdrawal"   : plus d'inscription ; abandon possible (facturé, mention au relevé)
// "locked"       : plus aucun changement, la session continue
// "finished"     : session terminée
export const getSessionPhase = (calendar, date = new Date()) => {
  const day = startOfDay(date);
  if (day < calendar.opensAt) return "notOpen";
  if (day <= calendar.modificationDeadline) return "registration";
  if (day <= calendar.withdrawalDeadline) return "withdrawal";
  if (day <= calendar.end) return "locked";
  return "finished";
};

// Session en cours à cette date, ou null entre deux sessions (vacances)
export const getSessionAt = (date = new Date()) => {
  const day = startOfDay(date);
  return (
    SESSIONS.map((s) => getSessionRange(s.key, day.getFullYear())).find((r) => r.start <= day && day <= r.end) ?? null
  );
};

// Prochaines sessions qui commencent APRÈS cette date (les n premières), en passant d'une année à l'autre
export const getUpcomingSessions = (date = new Date(), n = 1) => {
  const day = startOfDay(date);
  const result = [];
  for (let year = day.getFullYear(); result.length < n; year++) {
    for (const s of SESSIONS) {
      const r = getSessionRange(s.key, year);
      if (r.start > day) result.push(r);
      if (result.length === n) break;
    }
  }
  return result;
};

// Session en cours si on est dedans, sinon la prochaine (utile pendant les vacances)
export const getCurrentOrNextSession = (date = new Date()) => getSessionAt(date) ?? getUpcomingSessions(date, 1)[0];

// Dernière session commencée (même règle que le back) : pendant les vacances, c'est la session qui vient de
// finir. Le 28 décembre 2026 : Automne 2026, terminée.
export const getLastStartedSession = (date = new Date()) =>
  getSessionAt(date) ?? getPreviousSession(getUpcomingSessions(date, 1)[0]);

// Sessions ouvertes à l'inscription à cette date (1 ou 2), dans l'ordre chronologique.
// Les calendriers renvoyés contiennent les dates limites, pour les afficher.
export const getRegistrationSessions = (date = new Date()) => {
  const year = startOfDay(date).getFullYear();
  // L'ouverture se fait 4 mois avant : la session d'Hiver de l'année suivante peut déjà être ouverte
  return [year, year + 1]
    .flatMap((y) => SESSIONS.map((s) => getSessionCalendar(s.key, y)))
    .filter((cal) => getSessionPhase(cal, date) === "registration");
};

// Libellé : "Hiver 2026"
export const sessionLabel = ({ session, year }) => `${session} ${year}`;

// Session précédente : Hiver 2027 → Automne 2026
export const getPreviousSession = ({ session, year }) => {
  const i = SESSIONS.findIndex((s) => s.key === session);
  return i > 0
    ? getSessionRange(SESSIONS[i - 1].key, year)
    : getSessionRange(SESSIONS[SESSIONS.length - 1].key, year - 1);
};

// Les n dernières sessions, en finissant par la session en cours (ou la prochaine pendant les vacances),
// dans l'ordre chronologique. Ex. le 10 mars 2026 : Été 2025, Automne 2025, Hiver 2026.
export const getRecentSessions = (date = new Date(), n = 3) => {
  const result = [getCurrentOrNextSession(date)];
  while (result.length < n) result.unshift(getPreviousSession(result[0]));
  return result;
};

// Onglets des factures : les sessions récentes + celles déjà ouvertes à l'inscription (la facture d'une session
// existe dès l'inscription). Sans doublon, dans l'ordre chronologique, on garde les n plus récentes.
// Le 10 mars 2026 : Automne 2025, Hiver 2026, Été 2026.
export const getBillSessions = (date = new Date(), n = 3) => {
  const byLabel = new Map(
    [...getRecentSessions(date, n), ...getRegistrationSessions(date)].map((s) => [sessionLabel(s), s]),
  );
  return [...byLabel.values()].sort((a, b) => a.start - b.start).slice(-n);
};

// Libellé d'en-tête des tableaux de bord : "Session Hiver 2026", ou "Prochaine session : Hiver 2027" pendant les vacances
export const sessionHeaderLabel = (date = new Date()) => {
  const current = getSessionAt(date);
  return current
    ? `Session ${sessionLabel(current)}`
    : `Prochaine session : ${sessionLabel(getCurrentOrNextSession(date))}`;
};

// ── Copie d'une session vers une autre (même règle que le back) ──────────────
// Session d'arrivée : pas encore commencée à plus de 14 jours (notOpen ou registration), au plus tard l'année prochaine
export const getCopyTargets = (date = new Date()) => {
  const year = startOfDay(date).getFullYear();
  return [year, year + 1]
    .flatMap((y) => SESSIONS.map((s) => getSessionCalendar(s.key, y)))
    .filter((cal) => ["notOpen", "registration"].includes(getSessionPhase(cal, date)));
};

// Session de départ : les 6 dernières sessions, jusqu'à la courante (ou la prochaine pendant les vacances)
export const getCopySources = (date = new Date()) => getRecentSessions(date, 6);

// Sessions où le personnel peut inscrire (même hors délai) : toutes celles non terminées, jusqu'à l'année prochaine
export const getStaffRegistrationSessions = (date = new Date()) => {
  const year = startOfDay(date).getFullYear();
  return [year, year + 1]
    .flatMap((y) => SESSIONS.map((s) => getSessionCalendar(s.key, y)))
    .filter((cal) => getSessionPhase(cal, date) !== "finished");
};
// Sessions consultables dans le planning du personnel : la précédente, la session en cours (ou la prochaine
// pendant les vacances) et la suivante, dans l'ordre chronologique
export const getPlanningSessions = (date = new Date()) => {
  const current = getCurrentOrNextSession(date);
  return [getPreviousSession(current), current, getUpcomingSessions(current.start, 1)[0]];
};
