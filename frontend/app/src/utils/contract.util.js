import { fromIsoDate } from "./birthDate.util";

// Valeurs des enums du back (EmploymentType, OfferType, WorkShift) ; le libellé est en français
export const EMPLOYMENT_TYPE_OPTIONS = [
  { value: "FullTime", label: "Temps plein" },
  { value: "PartTime", label: "Temps partiel" },
];
export const OFFER_TYPE_OPTIONS = [
  { value: "Permanent",   label: "Permanent" },
  { value: "FixedTerm",   label: "Durée déterminée" },
  { value: "Temporary",   label: "Temporaire" },
  { value: "Replacement", label: "Remplacement" },
  { value: "Seasonal",    label: "Saisonnier" },
  { value: "Internship",  label: "Stage" },
];
export const WORK_SHIFT_OPTIONS = [
  { value: "Day",     label: "Jour" },
  { value: "Evening", label: "Soir" },
  { value: "Night",   label: "Nuit" },
];
export const labelOf = (options, value) => options.find((o) => o.value === value)?.label ?? value;

// Un poste est une offre : ouverte entre sa date d'ouverture et sa date de fermeture
export const offerState = (c) => {
  const today = new Date(); today.setHours(0, 0, 0, 0);
  const start = c.startingDate ? fromIsoDate(c.startingDate.slice(0, 10)) : null;
  const end   = c.endingDate   ? fromIsoDate(c.endingDate.slice(0, 10))   : null;
  if (end && end < today)     return { label: "Fermé",   cls: "bg-slate-100 text-slate-500 border-slate-200" };
  if (start && start > today) return { label: "À venir", cls: "bg-amber-50 text-amber-700 border-amber-100" };
  return { label: "Ouvert", cls: "bg-green-50 text-green-700 border-green-100" };
};
