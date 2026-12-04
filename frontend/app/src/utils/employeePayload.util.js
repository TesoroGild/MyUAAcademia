// Corps de POST /api/Employee/employee à partir du formulaire « Créer un employé » et du poste choisi.
// Le créateur n'est pas envoyé : le back prend l'appelant (createdByCode du corps ignoré).
// Fin réelle vide = contrat sans date de fin (null), comme pour une attribution.
export const buildEmployeePayload = (data, contract) => {
  // eslint-disable-next-line no-unused-vars
  const { createdByCode, ...fields } = data;
  return {
    ...fields,
    jobTitle: contract?.jobTitle ?? "",
    contractCode: contract?.code ?? null,
    realEndDate: data.realEndDate || null,
  };
};
