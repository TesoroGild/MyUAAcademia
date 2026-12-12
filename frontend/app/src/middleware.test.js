// @vitest-environment node
// Le middleware vit à la racine du projet Vercel (frontend/app) ; son test est sous src/ pour que Vitest le lance.
import middleware, { CLIENT_IP_HEADER, config } from "../middleware";

// next() de @vercel/functions encode la requête transmise dans des en-têtes x-middleware-* :
// x-middleware-override-headers liste les en-têtes gardés, x-middleware-request-<nom> donne leur valeur.
const forwarded = (response) => {
  const kept = (response.headers.get("x-middleware-override-headers") || "").split(",").filter(Boolean);
  return Object.fromEntries(kept.map((name) => [name, response.headers.get(`x-middleware-request-${name}`)]));
};

const call = (headers) => middleware(new Request("https://myua.vercel.app/api/Auth/login", { headers }));

describe("middleware Vercel : IP du visiteur pour l'API", () => {
  it("ne s'exécute que sur /api", () => {
    expect(config.matcher).toBe("/api/:path*");
  });

  it("transmet la vraie IP du visiteur", () => {
    const res = call({ "x-real-ip": "203.0.113.9" });
    expect(res.headers.get("x-middleware-next")).toBe("1");
    expect(forwarded(res)[CLIENT_IP_HEADER.toLowerCase()]).toBe("203.0.113.9");
  });

  it("écrase une IP forgée par le navigateur", () => {
    const res = call({ "x-real-ip": "203.0.113.9", [CLIENT_IP_HEADER]: "198.51.100.7" });
    expect(forwarded(res)[CLIENT_IP_HEADER.toLowerCase()]).toBe("203.0.113.9");
  });

  it("retire l'en-tête quand l'IP est inconnue", () => {
    const res = call({ [CLIENT_IP_HEADER]: "198.51.100.7", accept: "application/json" });
    expect(forwarded(res)).not.toHaveProperty(CLIENT_IP_HEADER.toLowerCase());
    expect(forwarded(res).accept).toBe("application/json");
  });

  it("laisse passer les autres en-têtes, dont X-Origin-Verify", () => {
    const res = call({ "x-real-ip": "203.0.113.9", "x-origin-verify": "secret", cookie: "session=abc" });
    expect(forwarded(res)["x-origin-verify"]).toBe("secret");
    expect(forwarded(res).cookie).toBe("session=abc");
  });
});
