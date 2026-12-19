import { isFailure, isPassing } from "./mention.util";

// Mention retenue par cours : une réussite l'emporte sur un échec (cours repris et réussi)
export const mentionsBySigle = (bulletins) => {
  const map = new Map();
  for (const b of Array.isArray(bulletins) ? bulletins : []) {
    if (!b?.sigle || !b.mention) continue;
    if (!map.has(b.sigle) || isPassing(b.mention)) map.set(b.sigle, b.mention);
  }
  return map;
};

// Statut d'un cours du programme dans le cheminement :
//   "done"     réussi (mention autre que E) ;
//   "upcoming" inscrit à une session qui n'a pas commencé (« Inscrit »), y compris une reprise après un E ;
//   "failed"   échoué (E), pas encore repris ;
//   "ongoing"  inscrit, sans mention pour l'instant (« En cours ») ;
//   "pending"  pas encore pris (« À prendre »).
export const courseStatus = (sigle, { enrolled, mentions, upcoming }) => {
  const mention = mentions.get(sigle);
  if (isPassing(mention)) return "done";
  if (upcoming.has(sigle)) return "upcoming";
  if (isFailure(mention)) return "failed";
  if (enrolled.has(sigle)) return "ongoing";
  return "pending";
};
