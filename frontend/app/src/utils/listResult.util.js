// Les services de liste renvoient le tableau en cas de succès, ou { success: false, message } en cas d'échec.
// La page garde une liste vide ET affiche le message, pour qu'un échec ne ressemble pas à une liste vraiment vide.
export const listOrError = (result, fallback = "Impossible de charger les données.") =>
  Array.isArray(result) ? { list: result, error: null } : { list: [], error: result?.message ?? fallback };
