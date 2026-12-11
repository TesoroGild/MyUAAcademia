const firstValidationError = (errors) =>
  errors && typeof errors === "object" ? (Object.values(errors).flat().find(Boolean) ?? null) : null;

const extractMessage = (data) => {
  if (!data) return null;
  if (typeof data === "string") return data;
  // Le message de validation (en français) passe avant le titre générique du ProblemDetails
  return data.message ?? data[""]?.[0] ?? firstValidationError(data.errors) ?? data.title ?? null;
};

export const fail = (error, fallback = "Une erreur est survenue.") =>
  error.response
    ? {
        success: false,
        status: error.response.status,
        code: error.response.data?.code,
        message: extractMessage(error.response.data) ?? fallback,
      }
    : { success: false, message: "Impossible de contacter le serveur" };
