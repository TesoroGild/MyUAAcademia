import { useCallback, useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { HiX } from "react-icons/hi";
import { getAssignmentsS } from "../services/employee.service";
import { grantedRoleLabel } from "../utils/roles.util";
import {
  assignContractPath,
  assignmentStatus,
  canEndAssignment,
  currentAndNext,
  periodLabel,
} from "../utils/assignment.util";
import EndContractModal from "./EndContractModal";

const Row = ({ label, value }) => (
  <div className="flex justify-between gap-4 text-sm py-1.5">
    <span className="text-slate-400">{label}</span>
    <span className="text-slate-800 text-right">{value || "—"}</span>
  </div>
);

const ContractCard = ({ title, assignment, onEnd }) => {
  const status = assignmentStatus(assignment.status);
  return (
    <section className="border border-slate-200 rounded-xl p-4">
      <div className="flex items-center justify-between mb-2">
        <h3 className="text-xs font-semibold text-slate-400 uppercase tracking-widest">{title}</h3>
        <span title={status.hint} className={`text-xs font-medium border px-2 py-0.5 rounded-full ${status.cls}`}>
          {status.label}
        </span>
      </div>
      <Row label="Poste" value={`${assignment.jobTitle} (${assignment.contractCode})`} />
      <Row label="Rôle" value={grantedRoleLabel(assignment.grantedRole)} />
      <Row label="Département" value={assignment.department} />
      <Row label="Période" value={periodLabel(assignment)} />
      <Row label="Salaire annuel" value={assignment.realSalary ? `${assignment.realSalary} $` : null} />
      {onEnd && canEndAssignment(assignment) && (
        <button onClick={() => onEnd(assignment)} className="mt-3 text-xs font-medium text-red-600 hover:text-red-800">
          Terminer le contrat
        </button>
      )}
    </section>
  );
};

// Panneau latéral « Voir le contrat » : l'employé, son contrat en cours et son prochain contrat
const EmployeeContractPanel = ({ employee, onClose, onChanged }) => {
  const [assignments, setAssignments] = useState(null);
  const [error, setError] = useState(null);
  const [ending, setEnding] = useState(null);
  const isAdmin = employee.userRole?.toLowerCase() === "admin";

  const load = useCallback(async () => {
    if (isAdmin) return setAssignments([]);
    const res = await getAssignmentsS(employee.code);
    if (res.success) setAssignments(res.assignments);
    else {
      setAssignments([]);
      setError(res.message);
    }
  }, [employee.code, isAdmin]);

  useEffect(() => {
    setAssignments(null);
    setError(null);
    load();
  }, [load]);

  const { current, next } = currentAndNext(assignments ?? []);

  return (
    <aside
      aria-label={`Contrat de ${employee.firstName} ${employee.lastName}`}
      className="fixed right-0 top-0 h-full w-full max-w-md bg-white border-l border-slate-200 shadow-xl z-40 flex flex-col"
    >
      <header className="h-16 px-6 flex items-center justify-between border-b border-slate-100 shrink-0">
        <div>
          <p className="text-sm font-semibold text-slate-900">
            {employee.firstName} {employee.lastName}
          </p>
          <p className="text-xs text-slate-400 font-mono">{employee.code}</p>
        </div>
        <button
          onClick={onClose}
          aria-label="Fermer le panneau"
          className="p-1.5 rounded-lg text-slate-400 hover:text-slate-700 hover:bg-slate-100"
        >
          <HiX className="w-5 h-5" />
        </button>
      </header>

      <div className="flex-1 overflow-y-auto p-6 flex flex-col gap-4">
        <section>
          <Row label="Courriel" value={employee.professionalEmail} />
          <Row label="Téléphone" value={employee.phoneNumber} />
        </section>

        {error && (
          <p role="alert" className="text-xs text-red-600 bg-red-50 border border-red-100 rounded-lg px-3 py-2">
            {error}
          </p>
        )}

        {isAdmin ? (
          <p className="text-sm text-slate-400">Compte institutionnel : aucun contrat.</p>
        ) : assignments === null ? (
          <p className="text-sm text-slate-400">Chargement...</p>
        ) : (
          <>
            {current ? (
              <ContractCard title="Contrat en cours" assignment={current} onEnd={setEnding} />
            ) : (
              <p className="text-sm text-slate-500 border border-dashed border-slate-200 rounded-xl p-4">
                Aucun contrat en cours : l&apos;employé n&apos;a pas accès à MyUA.
              </p>
            )}
            {next && <ContractCard title="Prochain contrat" assignment={next} onEnd={setEnding} />}
          </>
        )}
      </div>

      <footer className="shrink-0 border-t border-slate-100 px-6 py-4 flex items-center justify-between gap-3">
        <Link to={`/employee/${employee.code}`} className="text-xs font-medium text-slate-500 hover:text-slate-800">
          Voir la fiche (historique)
        </Link>
        {!isAdmin && (
          <Link
            to={assignContractPath(employee.code)}
            className="bg-blue-800 hover:bg-blue-900 text-white text-xs font-medium px-4 py-2 rounded-lg"
          >
            Attribuer un contrat
          </Link>
        )}
      </footer>

      {ending && (
        <EndContractModal
          assignment={ending}
          onClose={() => setEnding(null)}
          onEnded={() => {
            setEnding(null);
            load();
            onChanged?.();
          }}
        />
      )}
    </aside>
  );
};

export default EmployeeContractPanel;
