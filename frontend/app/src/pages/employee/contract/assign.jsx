import { useEffect, useMemo, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { HiCheck, HiX } from "react-icons/hi";
import Sidebar from "../../sidebar/sidebar";
import adminPicture from "../../../assets/img/Admin.jpg";
import SearchInput from "../../../components/SearchInput";
import { assignContractS, getAssignmentsS, getContractsS, getEmployeesS } from "../../../services/employee.service";
import { grantedRoleLabel, GRANTED_ROLE_OPTIONS } from "../../../utils/roles.util";
import { assignmentStatus, currentAndNext, fmtIsoDate } from "../../../utils/assignment.util";
import { EMPLOYMENT_TYPE_OPTIONS, labelOf, offerState } from "../../../utils/contract.util";

const inputCls =
  "border border-slate-300 rounded-lg px-3 py-2 text-sm text-slate-900 focus:outline-none focus:ring-2 focus:ring-blue-700 focus:border-transparent transition w-full bg-white";
const selectCls =
  "border border-slate-200 rounded-lg px-3 py-2 text-sm text-slate-700 bg-white focus:outline-none focus:ring-2 focus:ring-blue-700";

const fullName = (p) => [p.firstName, p.lastName].filter(Boolean).join(" ");
const normalize = (v) =>
  String(v ?? "")
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "")
    .toLowerCase();
const matches = (q, ...values) => !q || values.some((v) => normalize(v).includes(normalize(q)));
const isAdmin = (e) => e.userRole?.toLowerCase() === "admin";

const Chip = ({ active, onClick, children }) => (
  <button
    type="button"
    onClick={onClick}
    className={`text-xs font-medium px-3 py-1.5 rounded-full border transition-colors ${
      active
        ? "bg-blue-800 text-white border-blue-800"
        : "bg-white text-slate-600 border-slate-200 hover:border-slate-300"
    }`}
  >
    {children}
  </button>
);

const Panel = ({ title, count, children }) => (
  <section className="bg-white border border-slate-200 rounded-xl flex flex-col min-h-0">
    <header className="px-5 py-3 border-b border-slate-100 flex items-center justify-between">
      <h2 className="text-sm font-semibold text-slate-900">{title}</h2>
      <span className="text-xs text-slate-400">{count}</span>
    </header>
    {children}
  </section>
);

// ── Écran « Attribuer un contrat » : un employé à gauche, un poste à droite, puis les dates ──
const AssignContract = ({ user }) => {
  const [searchParams] = useSearchParams();
  const empFromUrl = searchParams.get("emp");

  const [employees, setEmployees] = useState([]);
  const [contracts, setContracts] = useState([]);
  const [assignments, setAssignments] = useState([]);

  // Gauche : par défaut les employés sans contrat en cours (fin de contrat, hors poste) ; l'admin n'en reçoit pas
  const [empQuery, setEmpQuery] = useState("");
  const [empScope, setEmpScope] = useState("withoutContract");
  // Droite : par défaut les offres ouvertes
  const [posteQuery, setPosteQuery] = useState("");
  const [openOnly, setOpenOnly] = useState(true);
  const [deptFilter, setDeptFilter] = useState("");
  const [roleFilter, setRoleFilter] = useState("");

  const [empCode, setEmpCode] = useState(empFromUrl ?? "");
  const [posteCode, setPosteCode] = useState("");
  const [form, setForm] = useState({ realStartingDate: "", realEndDate: "", realSalary: "" });
  const [error, setError] = useState(null);
  const [success, setSuccess] = useState(null);
  const [isSaving, setIsSaving] = useState(false);

  const load = async () => {
    const [e, c, a] = await Promise.all([getEmployeesS(), getContractsS(), getAssignmentsS()]);
    setEmployees(Array.isArray(e) ? e.filter((emp) => !isAdmin(emp)) : []);
    setContracts(c.success ? c.contracts : []);
    setAssignments(a.success ? a.assignments : []);
  };

  useEffect(() => {
    load();
  }, []);

  // Contrat en cours et prochain contrat de chaque employé
  const contractsOf = useMemo(() => {
    const byEmp = {};
    assignments.forEach((a) => {
      (byEmp[a.empCode] ??= []).push(a);
    });
    return (code) => currentAndNext(byEmp[code]);
  }, [assignments]);

  const shownEmployees = useMemo(
    () =>
      employees
        .filter((e) => empScope === "all" || e.code === empCode || !e.isOnDuty)
        .filter((e) => matches(empQuery, e.code, e.firstName, e.lastName))
        .sort((x, y) => normalize(fullName(x)).localeCompare(normalize(fullName(y)))),
    [employees, empScope, empQuery, empCode],
  );

  const departments = [...new Set(contracts.map((c) => c.department).filter(Boolean))].sort();
  const shownPostes = useMemo(
    () =>
      contracts
        .filter((c) => !openOnly || offerState(c).label === "Ouvert" || c.code === posteCode)
        .filter((c) => !deptFilter || c.department === deptFilter)
        .filter((c) => !roleFilter || c.grantedRole === roleFilter)
        .filter((c) => matches(posteQuery, c.code, c.jobTitle, c.department, c.faculty)),
    [contracts, openOnly, deptFilter, roleFilter, posteQuery, posteCode],
  );

  const employee = employees.find((e) => e.code === empCode) ?? null;
  const poste = contracts.find((c) => c.code === posteCode) ?? null;

  // Le salaire de base du poste sert de valeur de départ
  const choosePoste = (c) => {
    setPosteCode(c.code);
    setForm((f) => ({ ...f, realSalary: f.realSalary || (c.baseSalary ?? "") }));
    setError(null);
  };

  const chooseEmployee = (e) => {
    setEmpCode(e.code);
    setError(null);
    setSuccess(null);
  };

  const submit = async (ev) => {
    ev.preventDefault();
    if (form.realEndDate && form.realEndDate < form.realStartingDate)
      return setError("La date de fin doit être après la date de début.");
    setIsSaving(true);
    setError(null);
    // assignContractS ne lève pas d'exception : un échec renvoie { success: false, code, message }
    const res = await assignContractS(empCode, {
      contractCode: posteCode,
      realStartingDate: form.realStartingDate,
      realEndDate: form.realEndDate || undefined,
      realSalary: String(form.realSalary),
    });
    setIsSaving(false);
    if (!res.success) return setError(res.message);
    setSuccess({ name: fullName(employee), code: empCode, jobTitle: poste.jobTitle });
    setEmpCode("");
    setPosteCode("");
    setForm({ realStartingDate: "", realEndDate: "", realSalary: "" });
    load();
  };

  return (
    <div className="flex h-screen bg-slate-50 overflow-hidden">
      <Sidebar user={user} profilePic={adminPicture} />

      <main className="flex-1 flex flex-col overflow-hidden">
        <div className="h-16 bg-white border-b border-slate-200 flex items-center px-8 shrink-0">
          <div>
            <p className="text-sm font-semibold text-slate-900">Attribuer un contrat</p>
            <p className="text-xs text-slate-400">Choisissez un employé, puis un poste, puis les dates réelles</p>
          </div>
        </div>

        {success && (
          <div
            role="status"
            className="mx-8 mt-4 flex items-center justify-between gap-3 bg-green-50 border border-green-200 text-green-700 text-sm rounded-lg px-4 py-3"
          >
            <span className="flex items-center gap-2">
              <HiCheck className="w-4 h-4" />
              Contrat « {success.jobTitle} » attribué à {success.name}.{" "}
              <Link to={`/employee/${success.code}`} className="underline font-medium">
                Voir la fiche
              </Link>
            </span>
            <button onClick={() => setSuccess(null)} aria-label="Fermer" className="opacity-60 hover:opacity-100">
              <HiX className="w-4 h-4" />
            </button>
          </div>
        )}

        <div className="flex-1 min-h-0 grid grid-cols-1 lg:grid-cols-[minmax(280px,2fr)_3fr] gap-4 px-8 py-4">
          {/* ── Gauche : employés ── */}
          <Panel title="Employé" count={`${shownEmployees.length} affiché(s)`}>
            <div className="px-4 py-3 flex flex-col gap-2 border-b border-slate-100">
              <SearchInput
                value={empQuery}
                onChange={setEmpQuery}
                placeholder="Rechercher un employé"
                className="w-full"
              />
              <div className="flex gap-2">
                <Chip active={empScope === "withoutContract"} onClick={() => setEmpScope("withoutContract")}>
                  Sans contrat en cours
                </Chip>
                <Chip active={empScope === "all"} onClick={() => setEmpScope("all")}>
                  Tous
                </Chip>
              </div>
            </div>
            <ul aria-label="Employés" className="flex-1 overflow-y-auto divide-y divide-slate-50">
              {shownEmployees.length === 0 && (
                <li className="px-5 py-8 text-center text-sm text-slate-400">Aucun employé.</li>
              )}
              {shownEmployees.map((e) => {
                const { current, next } = contractsOf(e.code);
                const selected = e.code === empCode;
                return (
                  <li key={e.code}>
                    <button
                      type="button"
                      onClick={() => chooseEmployee(e)}
                      aria-pressed={selected}
                      className={`w-full text-left px-5 py-3 transition-colors ${selected ? "bg-blue-50" : "hover:bg-slate-50"}`}
                    >
                      <p className={`text-sm font-medium ${selected ? "text-blue-900" : "text-slate-900"}`}>
                        {fullName(e)} <span className="font-mono text-xs text-slate-400">{e.code}</span>
                      </p>
                      <p className="text-xs text-slate-500 mt-0.5">
                        {current
                          ? `${current.jobTitle} · ${assignmentStatus(current.status).label}`
                          : "Aucun contrat en cours"}
                      </p>
                      {next && (
                        <p className="text-xs text-amber-700 mt-0.5">
                          Prochain : {next.jobTitle} dès le {fmtIsoDate(next.realStartingDate)}
                        </p>
                      )}
                    </button>
                  </li>
                );
              })}
            </ul>
          </Panel>

          {/* ── Droite : postes ── */}
          <Panel title="Poste" count={`${shownPostes.length} affiché(s)`}>
            <div className="px-4 py-3 flex flex-wrap items-center gap-2 border-b border-slate-100">
              <SearchInput
                value={posteQuery}
                onChange={setPosteQuery}
                placeholder="Rechercher un poste"
                className="w-60"
              />
              <select
                aria-label="Département"
                value={deptFilter}
                onChange={(e) => setDeptFilter(e.target.value)}
                className={selectCls}
              >
                <option value="">Tous les départements</option>
                {departments.map((d) => (
                  <option key={d} value={d}>
                    {d}
                  </option>
                ))}
              </select>
              <select
                aria-label="Rôle"
                value={roleFilter}
                onChange={(e) => setRoleFilter(e.target.value)}
                className={selectCls}
              >
                <option value="">Tous les rôles</option>
                {GRANTED_ROLE_OPTIONS.map((o) => (
                  <option key={o.value} value={o.value}>
                    {o.label}
                  </option>
                ))}
              </select>
              <label className="flex items-center gap-1.5 text-xs text-slate-600">
                <input type="checkbox" checked={openOnly} onChange={(e) => setOpenOnly(e.target.checked)} />
                Offres ouvertes seulement
              </label>
            </div>
            <div className="flex-1 overflow-auto">
              {shownPostes.length === 0 ? (
                <p className="px-5 py-8 text-center text-sm text-slate-400">Aucun poste.</p>
              ) : (
                <table className="w-full text-sm">
                  <thead className="sticky top-0 bg-white">
                    <tr className="border-b border-slate-100 text-left text-xs text-slate-400 uppercase tracking-wide">
                      {["Code", "Intitulé", "Département", "Rôle", "Type", "Salaire de base", "Offre"].map((h) => (
                        <th key={h} className="py-2.5 px-3 font-medium whitespace-nowrap">
                          {h}
                        </th>
                      ))}
                    </tr>
                  </thead>
                  <tbody>
                    {shownPostes.map((c) => {
                      const selected = c.code === posteCode;
                      const state = offerState(c);
                      return (
                        <tr
                          key={c.code}
                          onClick={() => choosePoste(c)}
                          aria-selected={selected}
                          className={`border-b border-slate-50 cursor-pointer transition-colors ${selected ? "bg-blue-50" : "hover:bg-slate-50"}`}
                        >
                          <td className="py-2.5 px-3 font-mono text-xs text-slate-500 whitespace-nowrap">
                            <button
                              type="button"
                              onClick={(ev) => {
                                ev.stopPropagation();
                                choosePoste(c);
                              }}
                              aria-label={`Choisir le poste ${c.code}`}
                              className="hover:underline"
                            >
                              {c.code}
                            </button>
                          </td>
                          <td className="py-2.5 px-3 text-slate-800">{c.jobTitle}</td>
                          <td className="py-2.5 px-3 text-xs text-slate-500">
                            {c.department}
                            <br />
                            <span className="text-slate-400">{c.faculty}</span>
                          </td>
                          <td className="py-2.5 px-3 text-xs text-slate-600">{grantedRoleLabel(c.grantedRole)}</td>
                          <td className="py-2.5 px-3 text-xs text-slate-500">
                            {labelOf(EMPLOYMENT_TYPE_OPTIONS, c.typeOfEmployment)}
                          </td>
                          <td className="py-2.5 px-3 text-xs text-slate-500 whitespace-nowrap">
                            {c.baseSalary ? `${c.baseSalary} $` : "—"}
                          </td>
                          <td className="py-2.5 px-3">
                            <span className={`text-xs border px-2 py-0.5 rounded-full ${state.cls}`}>
                              {state.label}
                            </span>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              )}
            </div>
          </Panel>
        </div>

        {/* ── Bas : récapitulatif, dates et salaire ── */}
        <form
          onSubmit={submit}
          className="shrink-0 bg-white border-t border-slate-200 px-8 py-4 flex flex-wrap items-end gap-4"
        >
          <div className="flex-1 min-w-[240px] text-sm">
            <p className="text-xs font-semibold text-slate-400 uppercase tracking-widest mb-1">Récapitulatif</p>
            <p className="text-slate-700">
              {employee ? (
                <strong>{fullName(employee)}</strong>
              ) : (
                <span className="text-slate-400">Aucun employé choisi</span>
              )}
              {" → "}
              {poste ? (
                <strong>
                  {poste.jobTitle} · {poste.department} ({poste.code}) · {grantedRoleLabel(poste.grantedRole)}
                </strong>
              ) : (
                <span className="text-slate-400">aucun poste choisi</span>
              )}
            </p>
          </div>
          <div className="flex flex-col gap-1">
            <label htmlFor="assign-start" className="text-xs font-medium text-slate-600">
              Début réel<span className="text-red-500"> *</span>
            </label>
            <input
              id="assign-start"
              type="date"
              required
              value={form.realStartingDate}
              onChange={(e) => setForm((f) => ({ ...f, realStartingDate: e.target.value }))}
              className={inputCls}
            />
          </div>
          <div className="flex flex-col gap-1">
            <label htmlFor="assign-end" className="text-xs font-medium text-slate-600">
              Fin réelle (vide = sans fin)
            </label>
            <input
              id="assign-end"
              type="date"
              value={form.realEndDate}
              min={form.realStartingDate || undefined}
              onChange={(e) => setForm((f) => ({ ...f, realEndDate: e.target.value }))}
              className={inputCls}
            />
          </div>
          <div className="flex flex-col gap-1 w-36">
            <label htmlFor="assign-salary" className="text-xs font-medium text-slate-600">
              Salaire annuel ($)<span className="text-red-500"> *</span>
            </label>
            <input
              id="assign-salary"
              type="number"
              min="0"
              required
              value={form.realSalary}
              onChange={(e) => setForm((f) => ({ ...f, realSalary: e.target.value }))}
              className={inputCls}
            />
          </div>
          <button
            type="submit"
            disabled={!employee || !poste || isSaving}
            className="bg-blue-800 hover:bg-blue-900 disabled:bg-slate-200 disabled:text-slate-400 text-white text-sm font-medium px-6 py-2.5 rounded-lg transition-colors"
          >
            {isSaving ? "Attribution..." : "Attribuer"}
          </button>
          {error && (
            <p
              role="alert"
              className="w-full text-xs text-red-600 bg-red-50 border border-red-100 rounded-lg px-3 py-2"
            >
              {error}
            </p>
          )}
        </form>
      </main>
    </div>
  );
};

export default AssignContract;
