// Mentions : le back envoie et attend les noms de son énumération (« APlus »…), jamais « A+ » ni un nombre.
// Une seule table pour la saisie des notes, le bulletin et le cheminement. E = échec.
export const MENTIONS = [
  { value: "APlus", label: "A+", points: 4.3 },
  { value: "A", label: "A", points: 4.0 },
  { value: "AMinus", label: "A-", points: 3.7 },
  { value: "BPlus", label: "B+", points: 3.3 },
  { value: "B", label: "B", points: 3.0 },
  { value: "BMinus", label: "B-", points: 2.7 },
  { value: "CPlus", label: "C+", points: 2.3 },
  { value: "C", label: "C", points: 2.0 },
  { value: "CMinus", label: "C-", points: 1.7 },
  { value: "DPlus", label: "D+", points: 1.3 },
  { value: "D", label: "D", points: 1.0 },
  { value: "DMinus", label: "D-", points: 0.7 },
  { value: "E", label: "E", points: 0 },
];

const BY_VALUE = Object.fromEntries(MENTIONS.map((m) => [m.value, m]));

// « APlus » → « A+ ». Une valeur inconnue s'affiche telle quelle plutôt que de disparaître.
export const mentionLabel = (value) => (value ? (BY_VALUE[value]?.label ?? value) : "");

export const isFailure = (value) => value === "E";
export const isPassing = (value) => Boolean(BY_VALUE[value]) && !isFailure(value);

// Famille de la mention, pour les couleurs : "A", "B", "C", "D" ou "E"
export const mentionGroup = (value) => BY_VALUE[value]?.label[0] ?? null;
