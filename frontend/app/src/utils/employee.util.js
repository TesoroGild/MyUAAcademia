// Liste des employés : statut, poste en cours et filtres.
// Le poste vient du contrat en cours (grâce de 30 jours comprise), sinon du plus récent ; sans aucun poste
// (l'admin, par exemple), job, department, faculty, dateOfTakingOffice, typeOfOffer et typeOfEmployment sont null.

export const isAdminAccount = (emp) => emp?.userRole?.toLowerCase() === "admin";

// Statut calculé par le back (isOnDuty, hasAccess, isSuspended). Hors poste mais encore accès = fin de contrat.
export const statusOf = (emp) => {
  if (isAdminAccount(emp)) return { key: "institutional", label: "Compte institutionnel", tone: "purple" };
  if (emp.isSuspended) return { key: "suspended", label: "Suspendu", tone: "red" };
  if (emp.isOnDuty) return { key: "onDuty", label: "En poste", tone: "green" };
  if (emp.hasAccess)
    return { key: "grace", label: "Fin de contrat", tone: "amber", hint: "Accès maintenu pendant le délai de grâce" };
  return { key: "offDuty", label: "Hors poste", tone: "slate" };
};

// Point de couleur du statut (vue téléphone)
export const STATUS_DOT = {
  green: "bg-green-500",
  amber: "bg-amber-500",
  red: "bg-red-500",
  slate: "bg-slate-400",
  purple: "bg-violet-500",
};

// Filtre de statut ; « Actifs » (par défaut) = ceux qui peuvent se connecter et travailler
export const STATUS_FILTERS = [
  { value: "active", label: "Actifs", keys: ["onDuty", "grace", "institutional"] },
  { value: "onDuty", label: "En poste", keys: ["onDuty"] },
  { value: "grace", label: "Fin de contrat", keys: ["grace"] },
  { value: "offDuty", label: "Hors poste", keys: ["offDuty"] },
  { value: "suspended", label: "Suspendus", keys: ["suspended"] },
  { value: "all", label: "Tous", keys: null },
];

export const matchesStatus = (emp, filter) => {
  const keys = STATUS_FILTERS.find((f) => f.value === filter)?.keys;
  return !keys || keys.includes(statusOf(emp).key);
};

// Énumérations du back (noms C#) → libellés
export const OFFER_LABELS = {
  Permanent: "Permanent",
  FixedTerm: "Durée déterminée",
  Temporary: "Temporaire",
  Internship: "Stage",
  Seasonal: "Saisonnier",
  Replacement: "Remplacement",
};
export const EMPLOYMENT_LABELS = { FullTime: "Temps plein", PartTime: "Temps partiel" };

// « Permanent · Temps plein » ; une seule moitié si l'autre manque ; null sans poste
export const contractBadgeOf = (emp) => {
  const parts = [
    OFFER_LABELS[emp?.typeOfOffer] ?? emp?.typeOfOffer,
    EMPLOYMENT_LABELS[emp?.typeOfEmployment] ?? emp?.typeOfEmployment,
  ].filter(Boolean);
  return parts.length ? parts.join(" · ") : null;
};

// « Professeur | Informatique » ; sans poste : rien (la carte affiche « Aucun poste »)
export const positionOf = (emp) => [emp?.job, emp?.department].filter(Boolean).join(" | ") || null;

// "2024-08-15" → « 15 août 2024 », lu en date locale (sans décalage de fuseau) ; null si absente ou illisible
export const formatStartDate = (value) => {
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value ?? "");
  if (!m) return null;
  const date = new Date(Number(m[1]), Number(m[2]) - 1, Number(m[3]));
  return new Intl.DateTimeFormat("fr-CA", { day: "numeric", month: "short", year: "numeric" }).format(date);
};
