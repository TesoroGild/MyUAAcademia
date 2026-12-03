import { useEffect, useMemo, useState } from "react";
import { useSearchParams } from "react-router-dom";
import { HiPlus, HiSearch, HiX, HiCheck } from "react-icons/hi";
import Sidebar from "../../sidebar/sidebar";
import adminPicture from "../../../assets/img/Admin.jpg";
import { assignContractS, endAssignmentS, getAssignmentsS, getContractsS, getEmployeesS } from "../../../services/employee.service";
import { grantedRoleLabel } from "../../../utils/roles.util";
import { assignmentStatus, canEndAssignment, fmtIsoDate, periodLabel } from "../../../utils/assignment.util";
import { toIsoDate } from "../../../utils/birthDate.util";

const inputCls = "border border-slate-300 rounded-lg px-3 py-2.5 text-sm text-slate-900 focus:outline-none focus:ring-2 focus:ring-blue-700 focus:border-transparent transition w-full bg-white";

const STATUS_FILTERS = [
  { value: "",         label: "Toutes" },
  { value: "Active",   label: "En poste" },
  { value: "Upcoming", label: "À venir" },
  { value: "Grace",    label: "Délai de grâce" },
  { value: "Ended",    label: "Terminées" },
];

const keyOf = (a) => `${a.empCode}|${a.contractCode}`;
const fullName = (p) => [p.firstName, p.lastName].filter(Boolean).join(" ");

const Field = ({ id, label, required, hint, children }) => (
  <div className="flex flex-col gap-1.5">
    <label htmlFor={id} className="text-sm font-medium text-slate-700">
      {label}{required && <span className="text-red-500"> *</span>}
    </label>
    {children}
    {hint && <span className="text-xs text-slate-400">{hint}</span>}
  </div>
);

const Modal = ({ title, onClose, children }) => (
  <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 backdrop-blur-sm" onClick={onClose}>
    <div role="dialog" aria-label={title} className="bg-white rounded-2xl shadow-xl p-8 w-full max-w-lg mx-4 max-h-[90vh] overflow-y-auto" onClick={(e) => e.stopPropagation()}>
      <h2 className="text-lg font-semibold text-slate-900 mb-6">{title}</h2>
      {children}
    </div>
  </div>
);

const ErrorBox = ({ children }) => (
  <p role="alert" className="text-xs text-red-600 bg-red-50 border border-red-100 rounded-lg px-3 py-2">{children}</p>
);

// ── Fenêtre « Attribuer un contrat » ──────────────────────────────────────────
const AssignModal = ({ employees, contracts, initialEmpCode, onClose, onAssigned }) => {
  const [form, setForm] = useState({ empCode: initialEmpCode ?? "", contractCode: "", realStartingDate: "", realEndDate: "", realSalary: "" });
  const [error, setError] = useState(null);
  const [isSaving, setIsSaving] = useState(false);

  const set = (name, value) => setForm((f) => ({ ...f, [name]: value }));

  // Le salaire de base du poste sert de valeur de départ
  const choosePoste = (code) => {
    const poste = contracts.find((c) => c.code === code);
    setForm((f) => ({ ...f, contractCode: code, realSalary: f.realSalary || (poste?.baseSalary ?? "") }));
  };

  const submit = async (e) => {
    e.preventDefault();
    if (form.realEndDate && form.realEndDate < form.realStartingDate) {
      return setError("La date de fin doit être après la date de début.");
    }
    setIsSaving(true);
    setError(null);
    // assignContractS ne lève pas d'exception : un échec renvoie { success: false, code, message }
    const res = await assignContractS(form.empCode, {
      contractCode: form.contractCode,
      realStartingDate: form.realStartingDate,
      realEndDate: form.realEndDate || undefined,
      realSalary: String(form.realSalary),
    });
    setIsSaving(false);
    if (res.success) onAssigned(res.assignment);
    else setError(res.message);
  };

  return (
    <Modal title="Attribuer un contrat" onClose={onClose}>
      <form onSubmit={submit} className="flex flex-col gap-4">
        <Field id="assign-emp" label="Employé" required>
          <select id="assign-emp" required value={form.empCode} onChange={(e) => set("empCode", e.target.value)} className={inputCls}>
            <option value="">Sélectionner</option>
            {employees.map((emp) => <option key={emp.code} value={emp.code}>{fullName(emp)} ({emp.code})</option>)}
          </select>
        </Field>
        <Field id="assign-poste" label="Poste" required hint="Le rôle de l'employé vient du poste.">
          <select id="assign-poste" required value={form.contractCode} onChange={(e) => choosePoste(e.target.value)} className={inputCls}>
            <option value="">Sélectionner</option>
            {contracts.map((c) => (
              <option key={c.code} value={c.code}>
                {c.jobTitle}{c.department ? ` · ${c.department}` : ""} · {grantedRoleLabel(c.grantedRole)}
              </option>
            ))}
          </select>
        </Field>
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <Field id="assign-start" label="Début réel" required>
            <input id="assign-start" type="date" required value={form.realStartingDate} onChange={(e) => set("realStartingDate", e.target.value)} className={inputCls} />
          </Field>
          <Field id="assign-end" label="Fin réelle" hint="Vide = sans date de fin">
            <input id="assign-end" type="date" value={form.realEndDate} min={form.realStartingDate || undefined} onChange={(e) => set("realEndDate", e.target.value)} className={inputCls} />
          </Field>
        </div>
        <Field id="assign-salary" label="Salaire annuel ($)" required>
          <input id="assign-salary" type="number" min="0" required value={form.realSalary} onChange={(e) => set("realSalary", e.target.value)} className={inputCls} />
        </Field>

        {error && <ErrorBox>{error}</ErrorBox>}

        <button type="submit" disabled={isSaving} className="w-full bg-blue-800 hover:bg-blue-900 disabled:opacity-50 text-white font-medium rounded-lg py-2.5 text-sm transition-colors">
          {isSaving ? "Attribution..." : "Attribuer"}
        </button>
      </form>
      <button onClick={onClose} className="mt-4 w-full text-center text-xs text-slate-400 hover:text-slate-600">Annuler</button>
    </Modal>
  );
};

// ── Fenêtre « Terminer un contrat » (fin anticipée) ───────────────────────────
const EndModal = ({ assignment, onClose, onEnded }) => {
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
    const res = await endAssignmentS(assignment.empCode, assignment.contractCode, date);
    setIsSaving(false);
    if (res.success) onEnded(res.assignment);
    else setError(res.message);
  };

  return (
    <Modal title="Terminer le contrat" onClose={onClose}>
      <form onSubmit={submit} className="flex flex-col gap-4">
        <p className="text-sm text-slate-600">
          {fullName(assignment)} · {assignment.jobTitle}<br />
          <span className="text-xs text-slate-400">Démission, renvoi ou départ anticipé. L&apos;accès reste ouvert 30 jours après cette date.</span>
        </p>
        <Field id="end-date" label="Date de fin réelle" required>
          <input id="end-date" type="date" required value={date} onChange={(e) => setDate(e.target.value)}
            min={assignment.realStartingDate?.slice(0, 10)} max={max} className={inputCls} />
        </Field>
        {error && <ErrorBox>{error}</ErrorBox>}
        <button type="submit" disabled={isSaving} className="w-full bg-red-600 hover:bg-red-700 disabled:opacity-50 text-white font-medium rounded-lg py-2.5 text-sm transition-colors">
          {isSaving ? "Enregistrement..." : "Terminer le contrat"}
        </button>
      </form>
      <button onClick={onClose} className="mt-4 w-full text-center text-xs text-slate-400 hover:text-slate-600">Annuler</button>
    </Modal>
  );
};

// ── Page « Attributions » ─────────────────────────────────────────────────────
const Assignments = ({ user }) => {
  const [searchParams] = useSearchParams();
  const empFromUrl = searchParams.get("emp");

  const [assignments, setAssignments] = useState([]);
  const [employees, setEmployees]     = useState([]);
  const [contracts, setContracts]     = useState([]);
  const [statusFilter, setStatusFilter] = useState("");
  const [search, setSearch]           = useState("");
  const [assigning, setAssigning]     = useState(Boolean(empFromUrl));
  const [ending, setEnding]           = useState(null);
  const [alert, setAlert]             = useState(null);

  useEffect(() => {
    const load = async () => {
      const [a, e, c] = await Promise.all([getAssignmentsS(), getEmployeesS(), getContractsS()]);
      if (a.success) setAssignments(a.assignments);
      else setAlert({ type: "error", message: a.message });
      // Le compte admin ne reçoit pas de contrat (compte institutionnel)
      setEmployees((Array.isArray(e) ? e : []).filter((emp) => emp.userRole?.toLowerCase() !== "admin")
        .sort((x, y) => fullName(x).localeCompare(fullName(y))));
      setContracts(c.success ? c.contracts : []);
    };
    load();
  }, []);

  const displayed = useMemo(() => {
    const q = search.trim().toLowerCase();
    return assignments.filter((a) =>
      (!statusFilter || a.status === statusFilter) &&
      (!q || [a.empCode, a.firstName, a.lastName, a.jobTitle, a.contractCode].some((v) => v?.toLowerCase().includes(q)))
    );
  }, [assignments, statusFilter, search]);

  const onAssigned = (created) => {
    setAssignments((list) => [created, ...list]);
    setAssigning(false);
    setAlert({ type: "success", message: `Contrat attribué à ${fullName(created)}.` });
  };

  const onEnded = (updated) => {
    setAssignments((list) => list.map((a) => (keyOf(a) === keyOf(updated) ? { ...a, ...updated } : a)));
    setEnding(null);
    setAlert({ type: "success", message: `Contrat de ${fullName(updated)} terminé au ${fmtIsoDate(updated.realEndDate)}.` });
  };

  const activeCount = assignments.filter((a) => a.status === "Active").length;

  return (
    <div className="flex h-screen bg-slate-50 overflow-hidden">
      <Sidebar user={user} profilePic={adminPicture} />

      <main className="flex-1 overflow-y-auto">
        <div className="h-16 bg-white border-b border-slate-200 flex items-center justify-between px-8 sticky top-0 z-10">
          <div>
            <p className="text-sm font-semibold text-slate-900">Attributions</p>
            <p className="text-xs text-slate-400">{assignments.length} attribution(s) · {activeCount} en poste</p>
          </div>
          <button onClick={() => setAssigning(true)} className="flex items-center gap-2 bg-blue-800 hover:bg-blue-900 text-white text-sm font-medium px-4 py-2 rounded-lg transition-colors">
            <HiPlus className="w-4 h-4" /> Attribuer un contrat
          </button>
        </div>

        <div className="p-8 flex flex-col gap-6">
          {alert && (
            <div role="status" className={`flex items-center justify-between gap-3 border text-sm rounded-lg px-4 py-3 ${
              alert.type === "success" ? "bg-green-50 border-green-200 text-green-700" : "bg-red-50 border-red-200 text-red-700"
            }`}>
              <span className="flex items-center gap-2">{alert.type === "success" ? <HiCheck className="w-4 h-4" /> : <HiX className="w-4 h-4" />}{alert.message}</span>
              <button onClick={() => setAlert(null)} aria-label="Fermer" className="opacity-60 hover:opacity-100"><HiX className="w-4 h-4" /></button>
            </div>
          )}

          <div className="flex flex-wrap items-center gap-3">
            <div className="relative">
              <HiSearch className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
              <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Rechercher un employé ou un poste"
                className="border border-slate-300 rounded-lg pl-9 pr-3 py-2 text-sm w-72 focus:outline-none focus:ring-2 focus:ring-blue-700" />
            </div>
            {STATUS_FILTERS.map((f) => (
              <button key={f.value} onClick={() => setStatusFilter(f.value)}
                className={`text-xs font-medium px-3 py-2 rounded-full border transition-colors ${
                  statusFilter === f.value ? "bg-blue-800 text-white border-blue-800" : "bg-white text-slate-600 border-slate-200 hover:border-slate-300"
                }`}>
                {f.label}
              </button>
            ))}
          </div>

          <div className="bg-white border border-slate-200 rounded-xl overflow-hidden">
            {displayed.length === 0 ? (
              <p className="px-5 py-10 text-center text-sm text-slate-400">Aucune attribution.</p>
            ) : (
              <table className="w-full text-sm">
                <thead>
                  <tr className="border-b border-slate-100 text-left text-xs text-slate-400 uppercase tracking-wide">
                    <th className="py-3 px-5 font-medium">Employé</th>
                    <th className="py-3 px-5 font-medium">Poste</th>
                    <th className="py-3 px-5 font-medium">Rôle</th>
                    <th className="py-3 px-5 font-medium">Période</th>
                    <th className="py-3 px-5 font-medium">Statut</th>
                    <th className="py-3 px-5" />
                  </tr>
                </thead>
                <tbody>
                  {displayed.map((a) => {
                    const status = assignmentStatus(a.status);
                    return (
                      <tr key={keyOf(a)} className="border-b border-slate-50 last:border-0 hover:bg-slate-50">
                        <td className="py-3 px-5">
                          <p className="font-medium text-slate-900">{fullName(a)}</p>
                          <p className="text-xs text-slate-400 font-mono">{a.empCode}</p>
                        </td>
                        <td className="py-3 px-5">
                          <p className="text-slate-700">{a.jobTitle}</p>
                          <p className="text-xs text-slate-400">{a.department}</p>
                        </td>
                        <td className="py-3 px-5 text-slate-600">{grantedRoleLabel(a.grantedRole)}</td>
                        <td className="py-3 px-5 text-xs text-slate-500 whitespace-nowrap">{periodLabel(a)}</td>
                        <td className="py-3 px-5">
                          <span title={status.hint} className={`text-xs font-medium border px-2 py-0.5 rounded-full whitespace-nowrap ${status.cls}`}>{status.label}</span>
                        </td>
                        <td className="py-3 px-5 text-right">
                          {canEndAssignment(a) && (
                            <button onClick={() => setEnding(a)} aria-label={`Terminer ${a.contractCode} de ${a.empCode}`}
                              className="text-xs font-medium text-red-600 hover:text-red-800">
                              Terminer
                            </button>
                          )}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            )}
          </div>
        </div>
      </main>

      {assigning && (
        <AssignModal employees={employees} contracts={contracts} initialEmpCode={empFromUrl}
          onClose={() => setAssigning(false)} onAssigned={onAssigned} />
      )}
      {ending && <EndModal assignment={ending} onClose={() => setEnding(null)} onEnded={onEnded} />}
    </div>
  );
};

export default Assignments;
