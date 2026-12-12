// @vitest-environment node
// Le middleware vit à la racine du projet Vercel (frontend/app) ; son test est sous src/ pour que Vitest le lance.
import { vi } from "vitest";
import middleware, { API_ORIGIN, CLIENT_IP_HEADER, ORIGIN_VERIFY_HEADER, config } from "../middleware";

// rewrite() de @vercel/functions encode la requête relayée dans des en-têtes x-middleware-* :
// x-middleware-rewrite donne la destination, x-middleware-override-headers liste les en-têtes envoyés,
// x-middleware-request-<nom> donne leur valeur.
const forwarded = (response) => {
  const kept = (response.headers.get("x-middleware-override-headers") || "").split(",").filter(Boolean);
  return Object.fromEntries(kept.map((name) => [name, response.headers.get(`x-middleware-request-${name}`)]));
};

const IP = CLIENT_IP_HEADER.toLowerCase();
const VERIFY = ORIGIN_VERIFY_HEADER.toLowerCase();

const call = (headers, path = "/api/Auth/login") =>
  middleware(new Request(`https://myua.vercel.app${path}`, { headers }));

describe("middleware Vercel : relais de /api vers Render", () => {
  beforeEach(() => {
    vi.stubEnv("ORIGIN_VERIFY_SECRET", "le-vrai-secret");
  });

  afterEach(() => {
    vi.unstubAllEnvs();
  });

  it("ne s'exécute que sur /api", () => {
    expect(config.matcher).toBe("/api/:path*");
  });

  it("relaie vers Render en gardant le chemin et la query", () => {
    const res = call({}, "/api/Students/ABC123?session=H2027&page=2");
    expect(res.headers.get("x-middleware-rewrite")).toBe(`${API_ORIGIN}/api/Students/ABC123?session=H2027&page=2`);
  });

  it("transmet la vraie IP du visiteur", () => {
    const res = call({ "x-real-ip": "203.0.113.9" });
    expect(forwarded(res)[IP]).toBe("203.0.113.9");
  });

  it("écrase une IP forgée par le navigateur", () => {
    const res = call({ "x-real-ip": "203.0.113.9", [CLIENT_IP_HEADER]: "198.51.100.7" });
    expect(forwarded(res)[IP]).toBe("203.0.113.9");
  });

  it("retire l'en-tête d'IP quand l'IP est inconnue", () => {
    const res = call({ [CLIENT_IP_HEADER]: "198.51.100.7", accept: "application/json" });
    expect(forwarded(res)).not.toHaveProperty(IP);
    expect(forwarded(res).accept).toBe("application/json");
  });

  it("pose le secret X-Origin-Verify, même si le navigateur en envoie un", () => {
    expect(forwarded(call({}))[VERIFY]).toBe("le-vrai-secret");
    expect(forwarded(call({ [ORIGIN_VERIFY_HEADER]: "un-faux" }))[VERIFY]).toBe("le-vrai-secret");
  });

  it("ne laisse pas passer le X-Origin-Verify du navigateur si le secret manque", () => {
    vi.stubEnv("ORIGIN_VERIFY_SECRET", "");
    const res = call({ [ORIGIN_VERIFY_HEADER]: "un-faux" });
    expect(forwarded(res)).not.toHaveProperty(VERIFY);
  });

  it("n'envoie pas le Host de Vercel à Render", () => {
    const res = call({ host: "myua.vercel.app" });
    expect(forwarded(res)).not.toHaveProperty("host");
  });

  it("laisse passer les autres en-têtes, dont le cookie de session", () => {
    const res = call({ cookie: "session=abc", "content-type": "application/json" });
    expect(forwarded(res).cookie).toBe("session=abc");
    expect(forwarded(res)["content-type"]).toBe("application/json");
  });
});
