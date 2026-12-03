// Valeurs d'identité partagées par les formulaires : la clé est celle du back, le libellé est en français

// Enum LegalStatus du back
export const LEGAL_STATUS_OPTIONS = [
  { value: "Citizen",           label: "Citoyen canadien" },
  { value: "PermanentResident", label: "Résident permanent" },
  { value: "WorkPermit",        label: "Permis de travail" },
  { value: "StudyPermit",       label: "Permis d'études" },
];

export const SEXE_OPTIONS = [
  { value: "M", label: "Masculin" },
  { value: "F", label: "Féminin" },
  { value: "O", label: "Autre" },
  { value: "-", label: "Ne pas répondre" },
];

const labelOf = (options, value) => options.find((o) => o.value === value)?.label ?? value ?? "";

export const legalStatusLabel = (value) => labelOf(LEGAL_STATUS_OPTIONS, value);
export const sexeLabel = (value) => labelOf(SEXE_OPTIONS, value);
