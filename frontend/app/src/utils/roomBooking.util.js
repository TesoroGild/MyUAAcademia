// Réservation de salle (démo) : vérifications du formulaire, sans appel au back.
export const BOOKING_REASONS = ["Laboratoire", "Examen", "Autre"];

// Date du jour au format des champs date (AAAA-MM-JJ), en heure locale
export const todayInputValue = (now = new Date()) =>
  [now.getFullYear(), String(now.getMonth() + 1).padStart(2, "0"), String(now.getDate()).padStart(2, "0")].join("-");

// Renvoie { champ: message } ; un objet vide veut dire que la demande est valide
export const validateBooking = ({ date, start, end, reason }, now = new Date()) => {
  const errors = {};
  if (!date) errors.date = "Choisissez une date.";
  else if (date < todayInputValue(now)) errors.date = "La date est déjà passée.";
  if (!start) errors.start = "Choisissez une heure de début.";
  if (!end) errors.end = "Choisissez une heure de fin.";
  else if (start && end <= start) errors.end = "La fin doit être après le début.";
  if (!BOOKING_REASONS.includes(reason)) errors.reason = "Choisissez un motif.";
  return errors;
};
