// Corps de requête : seulement les champs affichés ; une valeur vide = inchangé (absente du JSON)
export const buildProfilePayload = (sections, form) =>
  Object.fromEntries(
    sections
      .flatMap((s) => s.fields)
      .map(({ id, type }) => {
        const v = form[id];
        if (v === "" || v === null || v === undefined) return [id, undefined];
        return [id, type === "nas" ? Number(v) : v];
      }),
  );
