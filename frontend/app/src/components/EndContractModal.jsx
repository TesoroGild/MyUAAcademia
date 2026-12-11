import { useState } from "react";
import { endAssignmentS } from "../services/employee.service";
import { toIsoDate } from "../utils/birthDate.util";

const inputCls =
  "border border-slate-300 rounded-lg px-3 py-2.5 text-sm text-slate-900 focus:outline-none focus:ring-2 focus:ring-blue-700 focus:border-transparent transition w-full bg-white";
const fullName = (p) => [p.firstName, p.lastName].filter(Boolean).join(" ");

// Fin anticipée d'une attribution (démission, renvoi) : on ne fait que raccourcir le contrat
const EndContractModal = ({ assignment, onClose, onEnded }) => {
  // Par défaut aujourd'hui, borné entre le début et la fin prévue
  const today = toIsoDate(new Date());
  const max = assignment.realEndDate?.slice(0, 10);
  const [date, setDate] = useState(max && today > max ? max : today);
  const [error, setError] = useState(null);
  const [isSaving, setIsSaving] = useState(false);

  const submit = async (e) => {
    e.preventDefault();
    setIsSaving(true);
    setError(null);
    // endAssignmentS ne lève pas d'exception : un échec renvoie { success: false, code, message }
    const res = await endAssignmentS(assignment.empCode, assignment.contractCode, date);
    setIsSaving(false);
    if (res.success) onEnded(res.assignment);
    else setError(res.message);
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 backdrop-blur-sm" onClick={onClose}>
      <div
        role="dialog"
        aria-label="Terminer le contrat"
        className="bg-white rounded-2xl shadow-xl p-8 w-full max-w-lg mx-4"
        onClick={(e) => e.stopPropagation()}
      >
        <h2 className="text-lg font-semibold text-slate-900 mb-6">Terminer le contrat</h2>
        <form onSubmit={submit} className="flex flex-col gap-4">
          <p className="text-sm text-slate-600">
            {fullName(assignment)} · {assignment.jobTitle}
            <br />
            <span className="text-xs text-slate-400">
              Démission, renvoi ou départ anticipé. L&apos;accès reste ouvert 30 jours après cette date.
            </span>
          </p>
          <div className="flex flex-col gap-1.5">
            <label htmlFor="end-date" className="text-sm font-medium text-slate-700">
              Date de fin réelle<span className="text-red-500"> *</span>
            </label>
            <input
              id="end-date"
              type="date"
              required
              value={date}
              onChange={(e) => setDate(e.target.value)}
              min={assignment.realStartingDate?.slice(0, 10)}
              max={max}
              className={inputCls}
            />
          </div>
          {error && (
            <p role="alert" className="text-xs text-red-600 bg-red-50 border border-red-100 rounded-lg px-3 py-2">
              {error}
            </p>
          )}
          <button
            type="submit"
            disabled={isSaving}
            className="w-full bg-red-600 hover:bg-red-700 disabled:opacity-50 text-white font-medium rounded-lg py-2.5 text-sm transition-colors"
          >
            {isSaving ? "Enregistrement..." : "Terminer le contrat"}
          </button>
        </form>
        <button onClick={onClose} className="mt-4 w-full text-center text-xs text-slate-400 hover:text-slate-600">
          Annuler
        </button>
      </div>
    </div>
  );
};

export default EndContractModal;
