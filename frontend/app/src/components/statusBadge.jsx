const STATUS_STYLE = {
  // Statuts d'une candidature (détail étudiant)
  Pending:  { label: "En attente", cls: "bg-amber-50 text-amber-700 border-amber-100" },
  Accepted: { label: "Admis",      cls: "bg-blue-50 text-blue-700 border-blue-100" },
  Enrolled: { label: "Inscrit",    cls: "bg-green-50 text-green-700 border-green-100" },
  Refused:  { label: "Refusé",     cls: "bg-red-50 text-red-700 border-red-100" },
  Declined: { label: "Décliné",    cls: "bg-slate-100 text-slate-500 border-slate-200" },
  // Statuts dérivés du dossier (liste étudiants)
  toProcess: { label: "À traiter", cls: "bg-amber-50 text-amber-700 border-amber-100" },
  admitted:  { label: "Admis",     cls: "bg-green-50 text-green-700 border-green-100" },
  refused:   { label: "Refusé",    cls: "bg-slate-100 text-slate-500 border-slate-200" },
  none:      { label: "Sans candidature", cls: "bg-slate-50 text-slate-400 border-slate-200" },
};

const StatusBadge = ({ status }) => {
  const s = STATUS_STYLE[status];
  if (!s) return null;
  return (
    <span className={`text-xs font-semibold border px-2 py-0.5 rounded-full whitespace-nowrap ${s.cls}`}>
      {s.label}
    </span>
  );
};

export default StatusBadge;
