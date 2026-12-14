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

  it("validation : lit le message, et garde le détail par champ dans errors", () => {
    const data = {
      success: false,
      message: "Numéro de téléphone invalide (format international, ex. +15145550123).",
      errors: { PhoneNumber: ["Numéro de téléphone invalide (format international, ex. +15145550123)."] },
    };
    const res = fail(httpError(400, data));
    expect(res.message).toBe("Numéro de téléphone invalide (format international, ex. +15145550123).");
    expect(res.errors).toEqual(data.errors);
  });

  it("n'affiche jamais un corps qui ne vient pas de l'API (page HTML d'un proxy, texte brut)", () => {
    expect(fail(httpError(502, "<html><body>Bad Gateway</body></html>")).message).toBe("Une erreur est survenue.");
  });

  it("les anciens formats ne sont plus lus (ModelState, ProblemDetails) : message par défaut", () => {
    expect(fail(httpError(404, { "": ["L'étudiant n'existe pas."] })).message).toBe("Une erreur est survenue.");
    expect(fail(httpError(500, { title: "An error occurred." })).message).toBe("Une erreur est survenue.");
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
