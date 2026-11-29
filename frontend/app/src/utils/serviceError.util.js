const extractMessage = (data) => {
  if (!data) return null;
  if (typeof data === "string") return data;
  return data.message ?? data[""]?.[0] ?? data.title ?? null;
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