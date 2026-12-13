import { describe, it, expect } from "vitest";
import { fail } from "./serviceError.util";

const httpError = (status, data) => ({ response: { status, data } });

describe("fail — formats d'erreur du back", () => {
  it("lit { message }", () => {
    expect(fail(httpError(409, { message: "Candidature déjà existante." }))).toEqual({
      success: false,
      status: 409,
      code: undefined,
      message: "Candidature déjà existante.",
    });
  });

  it('lit le ModelState { "": [...] }', () => {
    expect(fail(httpError(422, { "": ["L'étudiant existe déjà."] })).message).toBe("L'étudiant existe déjà.");
  });

  it("lit le ProblemDetails { title }", () => {
    expect(fail(httpError(400, { title: "One or more validation errors occurred." })).message).toBe(
      "One or more validation errors occurred.",
    );
  });

  it("préfère le premier message de validation au titre générique", () => {
    const data = {
      title: "One or more validation errors occurred.",
      errors: { PhoneNumber: ["Numéro de téléphone invalide (format international, ex. +15145550123)."] },
    };
    expect(fail(httpError(400, data)).message).toBe(
      "Numéro de téléphone invalide (format international, ex. +15145550123).",
    );
  });

  it("lit une réponse texte", () => {
    expect(fail(httpError(401, "Session expirée")).message).toBe("Session expirée");
  });

  it("garde le code métier (403 DEMO_ACCOUNT, 429 RATE_LIMITED)", () => {
    const r = fail(httpError(429, { success: false, code: "RATE_LIMITED", message: "Trop de tentatives." }));
    expect(r.code).toBe("RATE_LIMITED");
    expect(r.status).toBe(429);
  });

  it("utilise le message par défaut si le corps est vide", () => {
    expect(fail(httpError(404, null), "Document introuvable.").message).toBe("Document introuvable.");
    expect(fail(httpError(500, {})).message).toBe("Une erreur est survenue.");
  });

  it("signale un serveur injoignable (pas de réponse)", () => {
    expect(fail(new Error("Network Error"))).toEqual({
      success: false,
      message: "Impossible de contacter le serveur",
    });
  });
});

describe("fail — détail des erreurs (errors)", () => {
  it("transmet errors à la page, par exemple les lignes refusées d'un lot", () => {
    const res = fail(
      httpError(404, {
        success: false,
        message: "Étudiants introuvables : GONE-7. Aucune note n'a été enregistrée.",
        errors: { permanentCodes: ["GONE-7"] },
      }),
    );
    expect(res.errors).toEqual({ permanentCodes: ["GONE-7"] });
  });

  it("n'ajoute pas errors quand le back n'en envoie pas", () => {
    expect(fail(httpError(404, { success: false, message: "Introuvable." }))).not.toHaveProperty("errors");
  });
});
