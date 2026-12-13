// Lignes refusées d'un lot de notes : le back les donne dans `errors.permanentCodes` (étudiant inconnu)
// ou `errors.bulletins` (« CODE (SIGLE) » : étudiant non inscrit au cours)
export const rejectedCodesOf = (errors) =>
  new Set([...(errors?.permanentCodes ?? []), ...(errors?.bulletins ?? []).map((line) => line.split(" (")[0])]);
