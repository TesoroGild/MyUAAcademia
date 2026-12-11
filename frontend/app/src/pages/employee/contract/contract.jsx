import Sidebar from "../../sidebar/sidebar";
import adminPicture from "../../../assets/img/Admin.jpg";
import { useEffect, useState } from "react";
import { useForm } from "react-hook-form";
import { HiPlus, HiX, HiPencil, HiCheck, HiExclamation, HiBriefcase, HiClock, HiCurrencyDollar } from "react-icons/hi";
import { Link } from "react-router-dom";
import { createContractS, getContractsS, getAssignmentsS } from "../../../services/employee.service";
import { assignmentStatus, periodLabel } from "../../../utils/assignment.util";
import { GRANTED_ROLE_OPTIONS, grantedRoleLabel } from "../../../utils/roles.util";
import { fromIsoDate } from "../../../utils/birthDate.util";
import {
  EMPLOYMENT_TYPE_OPTIONS,
  OFFER_TYPE_OPTIONS,
  WORK_SHIFT_OPTIONS,
  labelOf,
  offerState,
} from "../../../utils/contract.util";

// ── Helpers ───────────────────────────────────────────────────────────────────
const inputCls =
  "border border-slate-300 rounded-lg px-3 py-2.5 text-sm text-slate-900 focus:outline-none focus:ring-2 focus:ring-blue-700 focus:border-transparent transition w-full bg-white";

const Field = ({ label, error, hint, required, children }) => (
  <div className="flex flex-col gap-1.5">
    <label className="text-xs font-semibold text-slate-500 uppercase tracking-wide">
      {label}
      {required && <span className="text-red-500 ml-0.5">*</span>}
    </label>
    {children}
    {hint && <p className="text-xs text-slate-400">{hint}</p>}
    {error && <p className="text-xs text-red-600">{error}</p>}
  </div>
);

const Alert = ({ type, message }) => {
  const s = {
    success: "bg-green-50 border-green-200 text-green-700",
    error: "bg-red-50 border-red-200 text-red-700",
    warning: "bg-amber-50 border-amber-200 text-amber-700",
  }[type];
  const Icon = type === "success" ? HiCheck : type === "warning" ? HiExclamation : HiX;
  return (
    <div className={`flex items-center gap-2 border rounded-xl px-4 py-3 text-sm ${s}`}>
      <Icon className="w-4 h-4 shrink-0" />
      {message}
    </div>
  );
};

const DEPARTMENTS = [
  "Danse",
  "Chimie",
  "Communication sociale et publique",
  "Éducation et pédagogie",
  "Enseignement",
  "Finance",
  "Géographie",
  "Histoire",
  "Informatique",
  "Mathématiques",
  "Psychologie",
  "Relations humaines",
  "Science politique",
];
const FACULTIES = [
  "Arts",
  "Communication",
  "Science politique et droit",
  "Sciences",
  "Sciences de l’éducation",
  "Sciences de la gestion",
  "Sciences humaines",
];

const fmtDate = (d) =>
  d
    ? fromIsoDate(d.slice(0, 10)).toLocaleDateString("fr-CA", { day: "numeric", month: "short", year: "numeric" })
    : "—";
const fmtSalary = (v) => (v ? `${Number(v).toLocaleString("fr-CA")} $` : "—");
// ── Page principale ───────────────────────────────────────────────────────────
const ContractCreate = ({ user }) => {
  const [contracts, setContracts] = useState([]);
  const [panel, setPanel] = useState(null); // null | "create" | "view"
  const [selected, setSelected] = useState(null);
  const [alert, setAlert] = useState(null);
  const [isLoading, setIsLoading] = useState(false);
  const [filterType, setFilterType] = useState("");
  const [assignments, setAssignments] = useState([]); // pour les titulaires de chaque poste

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm({
    defaultValues: {
      JobTitle: "",
      Description: "",
      TypeOfEmployment: "",
      TypeOfOffer: "",
      Department: "",
      Faculty: "",
      NumberOfHours: "",
      MinimumWage: "",
      MaximumWage: "",
      BaseSalary: "",
      StartingDate: "",
      EndingDate: "",
      Availability: "",
      WorkShift: "",
      GrantedRole: "",
    },
  });

  useEffect(() => {
    loadContracts();
    getAssignmentsS().then((res) => setAssignments(res.success ? res.assignments : []));
  }, []);

  const showAlert = (type, message) => {
    setAlert({ type, message });
    setTimeout(() => setAlert(null), 5000);
  };

  const loadContracts = async () => {
    try {
      const res = await getContractsS();
      res;
      setContracts(Array.isArray(res) ? res : (res?.contracts ?? res?.data ?? []));
    } catch (e) {
      console.error(e);
    }
  };

  const openCreate = () => {
    reset();
    setSelected(null);
    setPanel("create");
  };
  const openView = (c) => {
    setSelected(c);
    setPanel("view");
  };
  const closePanel = () => {
    setPanel(null);
    setSelected(null);
  };

  const onSubmit = async (data) => {
    setIsLoading(true);
    try {
      // Les dates arrivent déjà au format yyyy-MM-dd (champ date) : pas de conversion, donc pas de décalage de fuseau
      const result = await createContractS({ ...data, EndingDate: data.EndingDate || null });
      if (result.success) {
        showAlert("success", `Poste "${data.JobTitle}" créé avec succès.`);
        await loadContracts();
        closePanel();
      } else {
        showAlert("error", result.message);
      }
    } catch {
      showAlert("warning", "Impossible de contacter le serveur.");
    } finally {
      setIsLoading(false);
    }
  };

  const types = [...new Set(contracts.map((c) => c.typeOfEmployment).filter(Boolean))];
  const displayed = filterType ? contracts.filter((c) => c.typeOfEmployment === filterType) : contracts;
  const openCount = contracts.filter((c) => offerState(c).label === "Ouvert").length;

  return (
    <div className="flex h-screen bg-slate-50 overflow-hidden">
      <Sidebar user={user} profilePic={adminPicture} />

      <main className="flex-1 flex overflow-hidden">
        {/* ── Colonne liste ── */}
        <div
          className={`flex flex-col overflow-hidden transition-all duration-200 ${panel ? "w-1/2 border-r border-slate-200" : "w-full"}`}
        >
          {/* Top bar */}
          <div className="h-16 bg-white border-b border-slate-200 flex items-center justify-between px-8 shrink-0">
            <div>
              <p className="text-sm font-semibold text-slate-900">Postes</p>
              <p className="text-xs text-slate-400">
                {contracts.length} poste{contracts.length > 1 ? "s" : ""} · {openCount} ouvert{openCount > 1 ? "s" : ""}
              </p>
            </div>
            <button
              onClick={openCreate}
              className="flex items-center gap-2 bg-blue-800 hover:bg-blue-900 text-white text-sm font-medium px-4 py-2 rounded-lg transition-colors"
            >
              <HiPlus className="w-4 h-4" />
              Nouveau poste
            </button>
          </div>

          {alert && (
            <div className="px-8 pt-4">
              <Alert type={alert.type} message={alert.message} />
            </div>
          )}

          {/* Filtres */}
          <div className="px-8 pt-4 shrink-0 flex flex-wrap gap-2">
            <button
              onClick={() => setFilterType("")}
              className={`text-xs font-medium px-3 py-1.5 rounded-full border transition-colors ${!filterType ? "bg-blue-800 text-white border-blue-800" : "bg-white text-slate-600 border-slate-200 hover:border-blue-700"}`}
            >
              Tous
            </button>
            {types.map((t) => (
              <button
                key={t}
                onClick={() => setFilterType(filterType === t ? "" : t)}
                className={`text-xs font-medium px-3 py-1.5 rounded-full border transition-colors ${filterType === t ? "bg-blue-800 text-white border-blue-800" : "bg-white text-slate-600 border-slate-200 hover:border-blue-700"}`}
              >
                {labelOf(EMPLOYMENT_TYPE_OPTIONS, t)} ({contracts.filter((c) => c.typeOfEmployment === t).length})
              </button>
            ))}
          </div>

          {/* Liste contrats */}
          <div className="flex-1 overflow-y-auto px-8 py-4">
            {displayed.length === 0 ? (
              <div className="flex items-center justify-center h-32 text-slate-400 text-sm">Aucun poste.</div>
            ) : (
              <div className="flex flex-col gap-3">
                {displayed.map((c) => (
                  <button
                    key={c.code}
                    onClick={() => openView(c)}
                    className={`group bg-white border rounded-xl px-5 py-4 text-left flex items-start justify-between gap-4 transition-all hover:shadow-md ${
                      selected?.code === c.code
                        ? "border-blue-300 bg-blue-50/30"
                        : "border-slate-200 hover:border-slate-300"
                    }`}
                  >
                    <div className="min-w-0 flex-1">
                      <div className="flex items-center gap-2 flex-wrap mb-1">
                        <span className={`text-xs font-semibold border px-2 py-0.5 rounded-full ${offerState(c).cls}`}>
                          {offerState(c).label}
                        </span>
                        <p className="text-sm font-semibold text-slate-900 truncate">{c.jobTitle}</p>
                        <span className="text-xs font-medium text-purple-700 bg-purple-50 border border-purple-100 px-2 py-0.5 rounded-full">
                          {grantedRoleLabel(c.grantedRole)}
                        </span>
                      </div>
                      <div className="flex items-center gap-4 flex-wrap text-xs text-slate-400 mt-1">
                        {c.typeOfEmployment && (
                          <span className="flex items-center gap-1">
                            <HiBriefcase className="w-3 h-3" />
                            {labelOf(EMPLOYMENT_TYPE_OPTIONS, c.typeOfEmployment)}
                          </span>
                        )}
                        {c.numberOfHours && (
                          <span className="flex items-center gap-1">
                            <HiClock className="w-3 h-3" />
                            {c.numberOfHours}h/sem.
                          </span>
                        )}
                        {(c.minimumWage || c.maximumWage) && (
                          <span className="flex items-center gap-1">
                            <HiCurrencyDollar className="w-3 h-3" />
                            {fmtSalary(c.minimumWage)} – {fmtSalary(c.maximumWage)}
                          </span>
                        )}
                      </div>
                      <p className="text-xs text-slate-400 mt-1">
                        {fmtDate(c.startingDate)} → {fmtDate(c.endingDate)}
                      </p>
                    </div>
                    <HiPencil className="w-4 h-4 text-slate-300 group-hover:text-blue-700 transition-colors shrink-0 mt-1" />
                  </button>
                ))}
              </div>
            )}
          </div>
        </div>

        {/* ── Panneau latéral ── */}
        {panel && (
          <div className="w-1/2 flex flex-col overflow-hidden bg-white">
            <div className="h-16 border-b border-slate-200 flex items-center justify-between px-8 shrink-0">
              <p className="text-sm font-semibold text-slate-900">
                {panel === "create" ? "Nouveau poste" : selected?.jobTitle}
              </p>
              <button
                onClick={closePanel}
                className="p-1.5 rounded-lg hover:bg-slate-100 text-slate-400 transition-colors"
              >
                <HiX className="w-4 h-4" />
              </button>
            </div>

            <div className="flex-1 overflow-y-auto px-8 py-6">
              {/* ── Vue détail ── */}
              {panel === "view" && selected && (
                <div className="flex flex-col gap-5">
                  <div className="flex items-center gap-2">
                    <span
                      className={`text-xs font-semibold border px-2 py-0.5 rounded-full ${offerState(selected).cls}`}
                    >
                      {offerState(selected).label}
                    </span>
                    <span className="text-xs text-slate-400 border border-slate-200 px-2 py-0.5 rounded-full">
                      {labelOf(OFFER_TYPE_OPTIONS, selected.typeOfOffer)}
                    </span>
                  </div>

                  {selected.description && (
                    <div className="bg-slate-50 border border-slate-200 rounded-xl p-4">
                      <p className="text-xs font-semibold text-slate-500 uppercase tracking-wide mb-2">
                        Description du poste
                      </p>
                      <p className="text-sm text-slate-700 leading-relaxed">{selected.description}</p>
                    </div>
                  )}

                  <div className="grid grid-cols-2 gap-4">
                    {[
                      { label: "Rôle donné", value: grantedRoleLabel(selected.grantedRole) },
                      { label: "Type d'emploi", value: labelOf(EMPLOYMENT_TYPE_OPTIONS, selected.typeOfEmployment) },
                      {
                        label: "Heures / semaine",
                        value: selected.numberOfHours ? `${selected.numberOfHours}h` : null,
                      },
                      { label: "Disponibilité", value: selected.availability },
                      { label: "Salaire de base", value: fmtSalary(selected.baseSalary) },
                      { label: "Salaire minimum", value: fmtSalary(selected.minimumWage) },
                      { label: "Salaire maximum", value: fmtSalary(selected.maximumWage) },
                      { label: "Date d'ouverture", value: fmtDate(selected.startingDate) },
                      { label: "Date de fermeture", value: fmtDate(selected.endingDate) },
                      { label: "Quart de travail", value: labelOf(WORK_SHIFT_OPTIONS, selected.workShift) },
                    ].map(
                      ({ label, value }) =>
                        value && (
                          <div key={label}>
                            <p className="text-xs text-slate-400 uppercase tracking-wide font-medium">{label}</p>
                            <p className="text-sm font-medium text-slate-800 mt-0.5">{value}</p>
                          </div>
                        ),
                    )}
                  </div>

                  {/* Titulaires : les employés qui ont (ou ont eu) ce poste */}
                  <section>
                    <h3 className="text-xs text-slate-400 uppercase tracking-wide font-medium mb-2">Titulaires</h3>
                    {(() => {
                      const holders = assignments.filter((a) => a.contractCode === selected.code);
                      if (holders.length === 0)
                        return <p className="text-sm text-slate-400">Aucun employé n&apos;a ce poste.</p>;
                      return (
                        <ul className="border border-slate-200 rounded-xl divide-y divide-slate-100">
                          {holders.map((a) => {
                            const st = assignmentStatus(a.status);
                            return (
                              <li key={a.empCode} className="px-4 py-2.5 flex items-center justify-between gap-3">
                                <div className="min-w-0">
                                  <Link
                                    to={`/employee/${a.empCode}`}
                                    className="text-sm font-medium text-slate-800 hover:underline"
                                  >
                                    {a.firstName} {a.lastName}
                                  </Link>
                                  <p className="text-xs text-slate-400">{periodLabel(a)}</p>
                                </div>
                                <span
                                  className={`text-xs font-medium border px-2 py-0.5 rounded-full whitespace-nowrap ${st.cls}`}
                                >
                                  {st.label}
                                </span>
                              </li>
                            );
                          })}
                        </ul>
                      );
                    })()}
                  </section>

                  <div className="bg-blue-50 border border-blue-100 rounded-xl px-4 py-3 text-xs text-blue-700">
                    Pour lier un employé à ce poste : <strong>Créer un employé</strong> (nouvel employé) ou{" "}
                    <Link to="/employee/contracts/assign" className="underline font-medium">
                      Attribuer un contrat
                    </Link>{" "}
                    (employé existant).
                  </div>
                </div>
              )}

              {/* ── Formulaire création ── */}
              {panel === "create" && (
                <form onSubmit={handleSubmit(onSubmit)} className="flex flex-col gap-5">
                  <Field label="Intitulé du poste" required error={errors.JobTitle?.message}>
                    <input
                      type="text"
                      placeholder="ex. Chargé de cours — Informatique"
                      className={inputCls}
                      {...register("JobTitle", { required: "L'intitulé est requis." })}
                    />
                  </Field>

                  <Field
                    label="Rôle donné"
                    required
                    hint="Le rôle de l'employé dans MyUA vient du poste. Un compte admin ne se crée pas ici."
                    error={errors.GrantedRole?.message}
                  >
                    <select className={inputCls} {...register("GrantedRole", { required: "Le rôle est requis." })}>
                      <option value="" disabled>
                        Sélectionner
                      </option>
                      {GRANTED_ROLE_OPTIONS.map((o) => (
                        <option key={o.value} value={o.value}>
                          {o.label}
                        </option>
                      ))}
                    </select>
                  </Field>

                  <Field label="Description">
                    <textarea
                      rows={3}
                      placeholder="Décrivez les responsabilités du poste..."
                      className={inputCls}
                      {...register("Description")}
                    />
                  </Field>

                  <div className="grid grid-cols-2 gap-4">
                    <Field label="Type d'emploi" required error={errors.TypeOfEmployment?.message}>
                      <select className={inputCls} {...register("TypeOfEmployment", { required: "Requis." })}>
                        <option value="" disabled>
                          Sélectionner
                        </option>
                        {EMPLOYMENT_TYPE_OPTIONS.map((o) => (
                          <option key={o.value} value={o.value}>
                            {o.label}
                          </option>
                        ))}
                      </select>
                    </Field>
                    <Field label="Type d'offre" required error={errors.TypeOfOffer?.message}>
                      <select className={inputCls} {...register("TypeOfOffer", { required: "Requis." })}>
                        <option value="" disabled>
                          Sélectionner
                        </option>
                        {OFFER_TYPE_OPTIONS.map((o) => (
                          <option key={o.value} value={o.value}>
                            {o.label}
                          </option>
                        ))}
                      </select>
                    </Field>
                  </div>

                  <div className="grid grid-cols-2 gap-4">
                    <Field label="Département">
                      <select className={inputCls} {...register("Department")}>
                        <option value="">— Optionnel —</option>
                        {DEPARTMENTS.map((d) => (
                          <option key={d} value={d}>
                            {d}
                          </option>
                        ))}
                      </select>
                    </Field>
                    <Field label="Faculté">
                      <select className={inputCls} {...register("Faculty")}>
                        <option value="">— Optionnel —</option>
                        {FACULTIES.map((f) => (
                          <option key={f} value={f}>
                            {f}
                          </option>
                        ))}
                      </select>
                    </Field>
                  </div>

                  <div className="grid grid-cols-2 gap-4">
                    <Field label="Heures / semaine" hint="ex. 35">
                      <input type="number" min="1" className={inputCls} {...register("NumberOfHours")} />
                    </Field>
                    <Field label="Disponibilité" hint="ex. Immédiate, Janvier 2026">
                      <input
                        type="text"
                        placeholder="ex. Immédiate"
                        className={inputCls}
                        {...register("Availability")}
                      />
                    </Field>
                  </div>

                  {/* Salaires */}
                  <div className="bg-slate-50 border border-slate-200 rounded-xl p-4">
                    <p className="text-xs font-semibold text-slate-500 uppercase tracking-wide mb-3">Rémunération</p>
                    <div className="grid grid-cols-3 gap-3">
                      <Field label="Salaire de base ($)">
                        <input
                          type="number"
                          min="0"
                          placeholder="ex. 55000"
                          className={inputCls}
                          {...register("BaseSalary")}
                        />
                      </Field>
                      <Field label="Minimum ($)">
                        <input
                          type="number"
                          min="0"
                          placeholder="ex. 50000"
                          className={inputCls}
                          {...register("MinimumWage")}
                        />
                      </Field>
                      <Field label="Maximum ($)">
                        <input
                          type="number"
                          min="0"
                          placeholder="ex. 80000"
                          className={inputCls}
                          {...register("MaximumWage")}
                        />
                      </Field>
                    </div>
                  </div>

                  {/* Dates */}
                  <div className="grid grid-cols-2 gap-4">
                    <Field label="Date d'ouverture" required error={errors.StartingDate?.message}>
                      <input type="date" className={inputCls} {...register("StartingDate", { required: "Requis." })} />
                    </Field>
                    <Field label="Date de fermeture" hint="Optionnel">
                      <input type="date" className={inputCls} {...register("EndingDate")} />
                    </Field>
                  </div>

                  {/* Work Shift */}
                  <div className="grid grid-cols-2 gap-4">
                    <Field label="Quart de travail" required error={errors.WorkShift?.message}>
                      <select className={inputCls} {...register("WorkShift", { required: "Requis." })}>
                        <option value="" disabled>
                          Sélectionner
                        </option>
                        {WORK_SHIFT_OPTIONS.map((o) => (
                          <option key={o.value} value={o.value}>
                            {o.label}
                          </option>
                        ))}
                      </select>
                    </Field>
                  </div>

                  <div className="flex gap-3 pt-2">
                    <button
                      type="submit"
                      disabled={isLoading}
                      className="flex-1 bg-blue-800 hover:bg-blue-900 disabled:opacity-50 text-white font-medium rounded-lg py-2.5 text-sm transition-colors"
                    >
                      {isLoading ? "Création..." : "Créer le poste"}
                    </button>
                    <button
                      type="button"
                      onClick={closePanel}
                      className="px-4 border border-slate-200 hover:border-slate-300 text-slate-600 rounded-lg text-sm transition-colors"
                    >
                      Annuler
                    </button>
                  </div>
                </form>
              )}
            </div>
          </div>
        )}
      </main>
    </div>
  );
};

export default ContractCreate;
