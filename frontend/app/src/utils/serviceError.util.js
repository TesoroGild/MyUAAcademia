export const fail = (error) =>
  error.response
    ? { success: false, message: error.response.data?.message ?? "Une erreur est survenue.", code: error.response.data?.code }
    : { success: false, message: "Impossible de contacter le serveur" };