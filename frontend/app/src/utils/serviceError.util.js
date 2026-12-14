// Toutes les erreurs de l'API ont la forme { success: false, code?, message, errors? } (uniformisation du back,
// décembre 2026). Un corps d'une autre forme ne vient pas de l'API (page HTML d'un proxy, coupure…) :
// on ne l'affiche pas, on garde le message par défaut.
const extractMessage = (data) =>
  data && typeof data === "object" && typeof data.message === "string" ? data.message : null;

// `errors` (détail par champ ou par ligne, ex. les étudiants refusés d'un lot) n'est ajouté que s'il existe
export const fail = (error, fallback = "Une erreur est survenue.") => {
  if (!error.response) return { success: false, message: "Impossible de contacter le serveur" };
  const { status, data } = error.response;
  const errors =
    data && typeof data === "object" && data.errors && typeof data.errors === "object" ? data.errors : null;
  return {
    success: false,
    status,
    code: data?.code,
    message: extractMessage(data) ?? fallback,
    ...(errors && { errors }),
  };
};
