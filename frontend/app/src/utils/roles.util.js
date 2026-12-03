export const ADMIN_ROLES = ["admin", "director", "secretary"];

export const ROLES = ["admin", "director", "secretary", "professor", "student"];

// Rôles qu'un poste peut donner (Contracts.GrantedRole) : jamais Admin (compte institutionnel, créé en base), jamais Student
export const GRANTED_ROLE_OPTIONS = [
  { value: "Professor", label: "Professeur" },
  { value: "Director",  label: "Direction" },
  { value: "Secretary", label: "Secrétariat" },
  { value: "Cashier",   label: "Caisse" },
];

export const grantedRoleLabel = (value) => GRANTED_ROLE_OPTIONS.find((o) => o.value === value)?.label ?? value ?? "";
