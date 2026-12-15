// Garde-fou : la suite full-stack ne doit intercepter aucun appel réseau.
// Échoue (code 1) si un fichier de e2e-fullstack/ contient une interception de requêtes.
import { readdirSync, readFileSync, statSync } from "node:fs";
import { join } from "node:path";

const dossier = process.argv[2] ?? "e2e-fullstack";

// Toute forme d'interception ou de réponse simulée de Playwright
const interdits = [
  /\.route\s*\(/,
  /\.routeFromHAR\s*\(/,
  /\.routeWebSocket\s*\(/,
  /\.unroute\s*\(/,
  /\broute\.fulfill\s*\(/,
];

const fichiers = (d) =>
  readdirSync(d).flatMap((nom) => {
    const chemin = join(d, nom);
    if (statSync(chemin).isDirectory()) return fichiers(chemin);
    return /\.(js|jsx|mjs|cjs|ts)$/.test(nom) ? [chemin] : [];
  });

const trouves = [];
for (const fichier of fichiers(dossier)) {
  readFileSync(fichier, "utf8")
    .split("\n")
    .forEach((ligne, i) => {
      if (interdits.some((re) => re.test(ligne))) trouves.push(`${fichier}:${i + 1}: ${ligne.trim()}`);
    });
}

if (trouves.length > 0) {
  console.error(`Interception réseau interdite dans ${dossier} :\n${trouves.join("\n")}`);
  process.exit(1);
}
console.log(`OK : aucune interception réseau dans ${dossier}.`);
