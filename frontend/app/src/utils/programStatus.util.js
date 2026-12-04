export const PROGRAM_STATUS = {
  Pending:  "Pending",
  Accepted: "Accepted",
  Refused:  "Refused",
  Enrolled: "Enrolled",
  Declined: "Declined",
};

// Statut du dossier dérivé des candidatures (même règle que le back)
// toProcess : au moins une candidature en attente
// refused   : tout est refusé
// admitted  : le reste
export const getDossierStatus = (programs = []) => {
  if (programs.length === 0) return null;
  if (programs.some((p) => p.status === PROGRAM_STATUS.Pending)) return "toProcess";
  if (programs.every((p) => p.status === PROGRAM_STATUS.Refused)) return "refused";
  return "admitted";
};
