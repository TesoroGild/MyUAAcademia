import { fromIsoDate } from "./birthDate.util";

// Statut d'une attribution, calculé par le back (Upcoming, Active, Grace, Ended)
export const ASSIGNMENT_STATUS = {
  Upcoming: { label: "À venir",         cls: "bg-amber-50 text-amber-700 border-amber-100" },
  Active:   { label: "En poste",        cls: "bg-green-50 text-green-700 border-green-100" },
  Grace:    { label: "Délai de grâce",  cls: "bg-orange-50 text-orange-700 border-orange-100", hint: "Contrat terminé : accès maintenu 30 jours" },
  Ended:    { label: "Terminé",         cls: "bg-slate-100 text-slate-500 border-slate-200" },
};

export const assignmentStatus = (status) =>
  ASSIGNMENT_STATUS[status] ?? { label: status ?? "—", cls: "bg-slate-100 text-slate-500 border-slate-200" };

// Une fin anticipée ne fait que raccourcir un contrat pas encore terminé
export const canEndAssignment = (a) => a.status === "Upcoming" || a.status === "Active";

// "2027-01-05" -> "5 janv. 2027", sans décalage de fuseau
export const fmtIsoDate = (iso) =>
  iso ? fromIsoDate(iso.slice(0, 10)).toLocaleDateString("fr-CA", { day: "numeric", month: "short", year: "numeric" }) : null;

export const periodLabel = (a) =>
  `${fmtIsoDate(a.realStartingDate) ?? "—"} → ${fmtIsoDate(a.realEndDate) ?? "sans date de fin"}`;

// Contrat en cours (en poste, sinon en grâce) et prochain contrat (à venir, le plus proche) d'un employé
export const currentAndNext = (assignments = []) => ({
  current: assignments.find((a) => a.status === "Active") ?? assignments.find((a) => a.status === "Grace") ?? null,
  next: assignments
    .filter((a) => a.status === "Upcoming")
    .sort((a, b) => (a.realStartingDate ?? "").localeCompare(b.realStartingDate ?? ""))[0] ?? null,
});

// Lien vers l'écran d'affectation, avec l'employé déjà choisi
export const assignContractPath = (empCode) =>
  empCode ? `/employee/contracts/assign?emp=${encodeURIComponent(empCode)}` : "/employee/contracts/assign";
