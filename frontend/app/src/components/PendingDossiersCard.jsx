import { useNavigate } from "react-router-dom";
import { HiCheckCircle, HiChevronRight, HiExclamation } from "react-icons/hi";

const Row = ({ label, count, onClick }) => (
  <button
    onClick={onClick}
    disabled={count === 0}
    className="w-full flex items-center justify-between gap-3 px-5 py-3 text-left border-b border-amber-100 last:border-0 hover:bg-amber-100/50 disabled:hover:bg-transparent disabled:cursor-default transition-colors"
  >
    <span className={`text-sm ${count === 0 ? "text-slate-400" : "text-amber-900 font-medium"}`}>{label}</span>
    <span className="flex items-center gap-2">
      <span className={`text-xs font-semibold border px-2 py-0.5 rounded-full ${
        count === 0
          ? "bg-slate-100 text-slate-400 border-slate-200"
          : "bg-amber-100 text-amber-800 border-amber-200"
      }`}>
        {count}
      </span>
      {count > 0 && <HiChevronRight className="w-4 h-4 text-amber-600" />}
    </span>
  </button>
);

// Compteurs fournis par le parent (idéalement un seul endpoint qui renvoie { students, employees })
const PendingDossiersCard = ({ studentsCount = 0, employeesCount = 0 }) => {
  const navigate = useNavigate();
  const total = studentsCount + employeesCount;

  // Rien à faire : on le dit, plutôt que d'afficher une carte vide
  if (total === 0) {
    return (
      <div className="flex items-center gap-3 bg-white border border-slate-200 rounded-xl px-5 py-4">
        <HiCheckCircle className="w-5 h-5 text-green-600 shrink-0" />
        <div>
          <p className="text-sm font-semibold text-slate-900">Tout est à jour</p>
          <p className="text-xs text-slate-400">Aucun dossier en attente de décision.</p>
        </div>
      </div>
    );
  }

  return (
    <div className="bg-amber-50 border border-amber-200 rounded-xl overflow-hidden">
      <div className="flex items-center gap-3 px-5 py-4 border-b border-amber-200">
        <div className="w-8 h-8 rounded-full bg-amber-200 flex items-center justify-center shrink-0">
          <HiExclamation className="w-4 h-4 text-amber-800" />
        </div>
        <div>
          <p className="text-sm font-semibold text-amber-900">
            {total} dossier{total > 1 ? "s" : ""} à traiter
          </p>
          <p className="text-xs text-amber-700">Une décision de votre part est attendue.</p>
        </div>
      </div>

      <Row
        label="Candidatures étudiantes"
        count={studentsCount}
        onClick={() => navigate("/employee/student/list", { state: { filter: "toProcess" } })}
      />
      <Row
        label="Dossiers employés"
        count={employeesCount}
        onClick={() => navigate("/employee/employee/list")}
      />
    </div>
  );
};

export default PendingDossiersCard;
