// Refus du back à l'inscription / au retrait de cours (codes de la spec « calendrier »)
// Le back renvoie déjà un message en français : on l'affiche tel quel, ces textes ne servent que de secours.
const FALLBACK = {
  REGISTRATION_CLOSED: "Les inscriptions ne sont pas ouvertes pour cette session.",
  SESSION_FINISHED: "Cette session est terminée.",
  SCHEDULE_CONFLICT: "Un des cours entre en conflit d'horaire avec vos autres cours.",
  MAX_COURSES_REACHED: "Le maximum de cours par session est atteint.",
  NOT_IN_PROGRAM: "Ce cours ne fait pas partie d'un programme auquel vous êtes inscrit.",
  UNKNOWN_SESSION: "Session inconnue.",
  NOT_OWNER: "Vous ne pouvez modifier que vos propres inscriptions.",
};

// Ces refus signifient que la session n'est plus modifiable : la page doit se recharger
export const CLOSED_SESSION_CODES = ["REGISTRATION_CLOSED", "SESSION_FINISHED"];

export const registrationAlert = (res) => ({
  type: CLOSED_SESSION_CODES.includes(res?.code) ? "warning" : "error",
  message: res?.message || FALLBACK[res?.code] || "L'inscription a échoué. Veuillez réessayer.",
});
