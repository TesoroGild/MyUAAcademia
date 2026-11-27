export const GRADES = {
  Certificate:  { label: "Certificat" },
  Bachelor:     { label: "Baccalauréat" },
  Master:       { label: "Master" },
  Doctorate:    { label: "Doctorat" },
  BTS:          { label: "BTS" }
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