// Statistiques de visite sans cookie (GoatCounter).
// Rien n'est chargé ni envoyé sans code de site, ni en développement ni pendant les tests.

// Version figée du script, avec son empreinte publiée par GoatCounter (goatcounter.com/help/countjs-versions).
// Le navigateur refuse de l'exécuter si son contenu change d'un octet : un script tiers
// ne peut donc pas devenir malveillant sur nos pages, y compris celle de connexion.
const SCRIPT_URL = "https://gc.zgo.at/count.v5.js";
const SCRIPT_INTEGRITY = "sha384-atnOLvQb9t+jTSipvd75X2yginT4PjVbqDdlJAmxMm+wYElFmeR6EmLP5bYeoRVQ";
const MAX_PENDING = 20;

// Un segment qui ressemble à un identifiant : code permanent, code employé, sigle de cours, nombre, UUID…
const looksLikeId = (segment) => segment.length >= 3 && /\d/.test(segment) && /^[A-Za-z0-9-]+$/.test(segment);

// Les URL contiennent des données personnelles (/admin/student/CHEW7758200122, ?emp=DUPM…) :
// on n'envoie jamais la query string, et chaque identifiant devient « :id ».
export const analyticsPath = (pathname = "/") => {
  const path = pathname.split(/[?#]/)[0] || "/";
  const clean = path
    .split("/")
    .map((segment) => (looksLikeId(segment) ? ":id" : segment))
    .join("/");
  return clean.length > 1 ? clean.replace(/\/+$/, "") : "/";
};

// Le code de site ne s'applique qu'au build de production
export const analyticsCode = (env = import.meta.env) => (env.PROD && env.VITE_GOATCOUNTER_CODE) || null;

// Pages vues avant l'arrivée du script (chargé en asynchrone). Si un bloqueur l'empêche
// de charger, elles restent ici sans erreur, dans la limite de MAX_PENDING.
const pending = [];

const send = (win, path) => win.goatcounter.count({ path });

// Charge le script une seule fois. no_onload : c'est l'application qui compte chaque page,
// sinon le premier chargement serait compté deux fois, et avec son URL brute.
export const loadAnalytics = (code, doc = document, win = window) => {
  if (!code || doc.querySelector("script[data-goatcounter]")) return;
  const script = doc.createElement("script");
  script.async = true;
  script.src = SCRIPT_URL;
  script.integrity = SCRIPT_INTEGRITY;
  script.crossOrigin = "anonymous";
  script.dataset.goatcounter = `https://${code}.goatcounter.com/count`;
  script.dataset.goatcounterSettings = JSON.stringify({ no_onload: true });
  script.onload = () => {
    if (win.goatcounter?.count) pending.splice(0).forEach((path) => send(win, path));
  };
  doc.head.appendChild(script);
};

export const trackPageView = (pathname, win = window) => {
  const path = analyticsPath(pathname);
  if (win.goatcounter?.count) send(win, path);
  else if (pending.length < MAX_PENDING) pending.push(path);
};

// Pour les tests
export const resetAnalyticsQueue = () => {
  pending.length = 0;
};
