// Dans l'ordre logique des études (sert à l'ordre des filtres et des tuiles)
export const GRADES = {
  Certificate:  { label: "Certificat" },
  BTS:          { label: "BTS" },
  Bachelor:     { label: "Baccalauréat" },
  Master:       { label: "Master" },
  Doctorate:    { label: "Doctorat" },
};
export const gradeLabel = (g) => GRADES[g]?.label ?? g;

export const GRADE_KEYS = Object.keys(GRADES);

export const GRADE_BADGE = {
  Certificate: "bg-slate-100 text-slate-600 border-slate-200",
  BTS:         "bg-teal-50 text-teal-700 border-teal-100",
  Bachelor:    "bg-blue-50 text-blue-700 border-blue-100",
  Master:      "bg-violet-50 text-violet-700 border-violet-100",
  Doctorate:   "bg-amber-50 text-amber-700 border-amber-100",
};

// Niveaux à afficher : ceux connus du front, puis tout niveau renvoyé par le back que le front ne connaît pas
// encore (affiché avec sa clé brute en attendant son libellé) : un nouveau niveau ne casse rien
export const gradesOf = (programs) => [
  ...GRADE_KEYS,
  ...[...new Set(programs.map((p) => p.grade).filter((g) => g && !GRADES[g]))].sort(),
];
