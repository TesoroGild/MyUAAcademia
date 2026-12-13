const firstValidationError = (errors) =>
  errors && typeof errors === "object" ? (Object.values(errors).flat().find(Boolean) ?? null) : null;

const extractMessage = (data) => {
  if (!data) return null;
  if (typeof data === "string") return data;
  // Le message de validation (en français) passe avant le titre générique du ProblemDetails
  return data.message ?? data[""]?.[0] ?? firstValidationError(data.errors) ?? data.title ?? null;
};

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
