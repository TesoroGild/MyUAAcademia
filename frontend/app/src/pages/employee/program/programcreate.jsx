import Sidebar from "../../sidebar/sidebar";
import adminPicture from "../../../assets/img/Admin.jpg";
import { useEffect, useMemo, useState } from "react";
import { useForm } from "react-hook-form";
import { Link } from "react-router-dom";
import { HiCheck, HiPencil, HiTrash, HiPlus, HiX, HiExclamation, HiChevronRight, HiAcademicCap } from "react-icons/hi";
import { createProgramS, getProgramsS } from "../../../services/program.service";
import { GRADE_KEYS, GRADE_BADGE, gradeLabel, gradesOf } from "../../../utils/grades.utill";
import { useTableControls } from "../../../hooks/useTableControls";
import TablePagination from "../../../components/TablePagination";
import SearchInput from "../../../components/SearchInput";

// ── Options formulaire ────────────────────────────────────────────────────────
const DEPARTMENTS = [
  "Art visuel et médiatique",
  "Enseignement",
  "Informatique",
  "Mathématiques",
  "Ressources Humaines",
];
const FACULTIES = [
  "Arts",
  "Communication",
  "Développement durable",
  "Éducation",
  "Gestion",
  "Langues",
  "Santé",
  "Science politique et droit",
  "Sciences",
  "Sciences humaines",
];

// ── Champ formulaire réutilisable ─────────────────────────────────────────────
const Field = ({ label, error, children }) => (
  <div className="flex flex-col gap-1.5">
    <label className="text-xs font-semibold text-slate-500 uppercase tracking-wide">{label}</label>
    {children}
    {error && <p className="text-xs text-red-600">{error}</p>}
  </div>
);

const inputCls =
  "border border-slate-300 rounded-lg px-3 py-2.5 text-sm text-slate-900 focus:outline-none focus:ring-2 focus:ring-blue-700 focus:border-transparent transition w-full";

// ── Alert inline ──────────────────────────────────────────────────────────────
const Alert = ({ type, message }) => {
  const s = {
    success: "bg-green-50 border-green-200 text-green-700",
    error: "bg-red-50 border-red-200 text-red-700",
    warning: "bg-amber-50 border-amber-200 text-amber-700",
  }[type];
  const Icon = type === "success" ? HiCheck : type === "warning" ? HiExclamation : HiX;
  return (
    <div className={`flex items-center gap-2 border rounded-lg px-4 py-3 text-sm ${s}`}>
      <Icon className="w-4 h-4 shrink-0" />
      {message}
    </div>
  );
};

const PROGRAM_SEARCH_KEYS = ["title", "programName", "department", "faculty"];
const NO_BADGE = "bg-slate-100 text-slate-600 border-slate-200";

const SORT_OPTIONS = [
  { value: "title|asc", label: "Nom (A → Z)" },
  { value: "title|desc", label: "Nom (Z → A)" },
  { value: "department|asc", label: "Département" },
];

// ── Tuile d'un niveau (page d'accueil des programmes) ─────────────────────────
const LevelTile = ({ grade, count, onOpen }) => (
  <button
    type="button"
    onClick={() => onOpen(grade)}
    aria-label={`${gradeLabel(grade)} : ${count} programme(s)`}
    className={`group flex flex-col items-start justify-between gap-6 border rounded-2xl p-5 min-h-[150px] text-left transition-all hover:-translate-y-0.5 hover:shadow-md ${GRADE_BADGE[grade] ?? NO_BADGE}`}
  >
    <HiAcademicCap className="w-8 h-8 opacity-70" aria-hidden="true" />
    <div className="w-full">
      <p className="text-lg font-semibold">{gradeLabel(grade)}</p>
      <p className="text-xs opacity-80 flex items-center justify-between">
        {count} programme{count > 1 ? "s" : ""}
        <HiChevronRight className="w-4 h-4 opacity-0 group-hover:opacity-100 transition-opacity" aria-hidden="true" />
      </p>
    </div>
  </button>
);

// Lien vers la page « Cours du programme », déjà filtrée sur ce programme
const programCoursesPath = (title) => `/employee/program/class?program=${encodeURIComponent(title)}`;

// ── Carte d'un programme : un clic mène à ses cours ; les boutons modifient ou suppriment ─
const ProgramCard = ({ program: p, isSelected, onEdit, onDelete }) => (
  <div
    className={`group bg-white border rounded-xl px-5 py-4 flex items-center justify-between gap-4 transition-colors ${
      isSelected ? "border-blue-300 bg-blue-50/30" : "border-slate-200 hover:border-slate-300"
    }`}
  >
    <Link to={programCoursesPath(p.title)} aria-label={`Voir les cours de ${p.title}`} className="min-w-0 flex-1">
      <div className="flex items-center gap-2 flex-wrap">
        <span
          className={`text-xs font-semibold border px-2 py-0.5 rounded-full shrink-0 ${GRADE_BADGE[p.grade] ?? NO_BADGE}`}
        >
          {gradeLabel(p.grade)}
        </span>
        <p className="text-sm font-semibold text-slate-900 truncate">{p.title}</p>
      </div>
      <p className="text-xs text-slate-500 mt-1 truncate">{p.programName}</p>
      <p className="text-xs text-slate-400 mt-0.5">
        {p.faculty} · {p.department}
      </p>
      <p className="text-xs font-medium text-blue-700 mt-1.5 flex items-center gap-0.5 opacity-70 group-hover:opacity-100">
        Voir les cours <HiChevronRight className="w-3.5 h-3.5" aria-hidden="true" />
      </p>
    </Link>
    <div className="flex items-center gap-1 shrink-0">
      <button
        onClick={() => onEdit(p)}
        title="Modifier"
        aria-label={`Modifier ${p.title}`}
        className="p-2 rounded-lg border border-slate-200 hover:border-blue-700 hover:text-blue-800 text-slate-500 transition-colors"
      >
        <HiPencil className="w-4 h-4" />
      </button>
      <button
        onClick={() => onDelete(p)}
        title="Supprimer"
        aria-label={`Supprimer ${p.title}`}
        className="p-2 rounded-lg border border-slate-200 hover:border-red-300 hover:text-red-600 text-slate-500 transition-colors"
      >
        <HiTrash className="w-4 h-4" />
      </button>
    </div>
  </div>
);

// ── Page principale ───────────────────────────────────────────────────────────
const ProgramCreate = ({ user }) => {
  const [programs, setPrograms] = useState([]);
  const [panel, setPanel] = useState(null); // null | "create" | "edit" | "delete"
  const [selected, setSelected] = useState(null); // programme sélectionné pour edit/delete
  const [alert, setAlert] = useState(null); // { type, message }
  const [isLoading, setIsLoading] = useState(false);
  const [level, setLevel] = useState(null); // null = tuiles des niveaux ; sinon le niveau ouvert
  const [deptFilter, setDeptFilter] = useState("");

  const {
    register,
    handleSubmit,
    reset,
    setValue,
    formState: { errors },
  } = useForm({
    defaultValues: {
      title: "",
      programName: "",
      descriptions: "",
      grade: "",
      department: "",
      faculty: "",
      employeeCode: user?.code ?? "",
    },
  });

  useEffect(() => {
    getPrograms();
  }, []);

  const showAlert = (type, message) => {
    setAlert({ type, message });
    setTimeout(() => setAlert(null), 5000);
  };

  const getPrograms = async () => {
    try {
      // getProgramsS renvoie la liste, ou { success: false, message } en cas d'échec
      const list = await getProgramsS();
      setPrograms(Array.isArray(list) ? list : []);
    } catch (e) {
      console.error(e);
    }
  };

  // Depuis un niveau ouvert, le nouveau programme est pré-rempli avec ce niveau
  const openCreate = () => {
    reset({
      title: "",
      programName: "",
      descriptions: "",
      grade: level ?? "",
      department: "",
      faculty: "",
      employeeCode: user?.code ?? "",
    });
    setSelected(null);
    setPanel("create");
  };

  const openEdit = (program) => {
    setSelected(program);
    setValue("title", program.title);
    setValue("programName", program.programName);
    setValue("descriptions", program.descriptions);
    setValue("grade", program.grade);
    setValue("department", program.department);
    setValue("faculty", program.faculty);
    setPanel("edit");
  };

  const openDelete = (program) => {
    setSelected(program);
    setPanel("delete");
  };

  const closePanel = () => {
    setPanel(null);
    setSelected(null);
  };

  const onSubmit = async (data) => {
    setIsLoading(true);
    try {
      const result = await createProgramS(data);
      if (result) {
        showAlert("success", `Programme "${data.title}" créé avec succès.`);
        reset();
        setPanel(null);
        await getPrograms();
      } else {
        showAlert("error", "Une erreur est survenue lors de la création.");
      }
    } catch (e) {
      console.error(e);
      showAlert("warning", "Impossible de contacter le serveur.");
    } finally {
      setIsLoading(false);
    }
  };

  // Tuiles : un compte par niveau. Liste : le niveau ouvert (ou tous, pour la recherche globale sur les tuiles)
  const grades = useMemo(() => gradesOf(programs), [programs]);
  const countOf = (g) => programs.filter((p) => p.grade === g).length;

  const levelPrograms = useMemo(
    () => programs.filter((p) => (!level || p.grade === level) && (!deptFilter || p.department === deptFilter)),
    [programs, level, deptFilter],
  );
  const table = useTableControls(levelPrograms, {
    searchKeys: PROGRAM_SEARCH_KEYS,
    initialSort: { key: "title", dir: "asc" },
  });
  const departments = [
    ...new Set(
      programs
        .filter((p) => !level || p.grade === level)
        .map((p) => p.department)
        .filter(Boolean),
    ),
  ].sort();

  const openLevel = (g) => {
    setLevel(g);
    setDeptFilter("");
    table.setQuery("");
  };
  const backToLevels = () => {
    setLevel(null);
    setDeptFilter("");
    table.setQuery("");
  };

  // Sur les tuiles, taper une recherche affiche les résultats de tous les niveaux à la place des tuiles
  const showTiles = !level && !table.query.trim();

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
              <p className="text-sm font-semibold text-slate-900">Programmes</p>
              <p className="text-xs text-slate-400">
                {programs.length} programme{programs.length > 1 ? "s" : ""}
              </p>
            </div>
            <button
              onClick={openCreate}
              className="flex items-center gap-2 bg-blue-800 hover:bg-blue-900 text-white text-sm font-medium px-4 py-2 rounded-lg transition-colors"
            >
              <HiPlus className="w-4 h-4" />
              Nouveau programme
            </button>
          </div>

          {/* Alertes */}
          {alert && (
            <div className="px-8 pt-4">
              <Alert type={alert.type} message={alert.message} />
            </div>
          )}

          <div className="flex-1 overflow-y-auto px-8 py-6 flex flex-col gap-5">
            {/* Fil d'Ariane : Niveaux › Master */}
            {level && (
              <nav aria-label="Fil d'Ariane" className="flex items-center gap-1.5 text-sm">
                <button onClick={backToLevels} className="text-blue-700 hover:text-blue-900 font-medium">
                  Niveaux
                </button>
                <HiChevronRight className="w-4 h-4 text-slate-300" aria-hidden="true" />
                <span className="text-slate-900 font-semibold">{gradeLabel(level)}</span>
              </nav>
            )}

            {/* Recherche (globale sur les tuiles, limitée au niveau ouvert), filtre et tri */}
            <div className="flex flex-wrap items-center gap-3">
              <SearchInput
                value={table.query}
                onChange={table.setQuery}
                placeholder={level ? `Rechercher dans ${gradeLabel(level)}` : "Rechercher un programme"}
              />
              {level && (
                <>
                  <select
                    aria-label="Département"
                    value={deptFilter}
                    onChange={(e) => setDeptFilter(e.target.value)}
                    className="border border-slate-200 rounded-lg px-3 py-2 text-sm text-slate-700 bg-white focus:outline-none focus:ring-2 focus:ring-blue-700"
                  >
                    <option value="">Tous les départements</option>
                    {departments.map((d) => (
                      <option key={d} value={d}>
                        {d}
                      </option>
                    ))}
                  </select>
                  <select
                    aria-label="Trier par"
                    value={table.sort ? `${table.sort.key}|${table.sort.dir}` : ""}
                    onChange={(e) => {
                      const [key, dir] = e.target.value.split("|");
                      table.setSort({ key, dir });
                    }}
                    className="border border-slate-200 rounded-lg px-3 py-2 text-sm text-slate-700 bg-white focus:outline-none focus:ring-2 focus:ring-blue-700"
                  >
                    {SORT_OPTIONS.map((o) => (
                      <option key={o.value} value={o.value}>
                        {o.label}
                      </option>
                    ))}
                  </select>
                </>
              )}
            </div>

            {showTiles ? (
              // Autant de colonnes que la largeur le permet : un nouveau niveau passe à la ligne tout seul
              <div className="grid gap-4 grid-cols-[repeat(auto-fill,minmax(190px,1fr))]">
                {grades.map((g) => (
                  <LevelTile key={g} grade={g} count={countOf(g)} onOpen={openLevel} />
                ))}
              </div>
            ) : table.total === 0 ? (
              <div className="flex flex-col items-center justify-center h-40 text-slate-400 text-sm">
                {level ? `Aucun programme en ${gradeLabel(level)}.` : "Aucun programme trouvé."}
              </div>
            ) : (
              <div className="flex flex-col gap-3">
                {table.pageRows.map((p) => (
                  <ProgramCard
                    key={p.title}
                    program={p}
                    isSelected={selected?.title === p.title}
                    onEdit={openEdit}
                    onDelete={openDelete}
                  />
                ))}
                <div className="bg-white border border-slate-200 rounded-xl">
                  <TablePagination
                    page={table.page}
                    pageCount={table.pageCount}
                    pageSize={table.pageSize}
                    total={table.total}
                    onPage={table.setPage}
                    onPageSize={table.setPageSize}
                    label="programme(s)"
                  />
                </div>
              </div>
            )}
          </div>
        </div>

        {/* ── Panneau latéral ── */}
        {panel && (
          <div className="w-1/2 flex flex-col overflow-hidden bg-white">
            {/* En-tête panneau */}
            <div className="h-16 border-b border-slate-200 flex items-center justify-between px-8 shrink-0">
              <p className="text-sm font-semibold text-slate-900">
                {panel === "create" && "Nouveau programme"}
                {panel === "edit" && `Modifier — ${selected?.title}`}
                {panel === "delete" && "Supprimer un programme"}
              </p>
              <button
                onClick={closePanel}
                className="p-1.5 rounded-lg hover:bg-slate-100 text-slate-400 transition-colors"
              >
                <HiX className="w-4 h-4" />
              </button>
            </div>

            <div className="flex-1 overflow-y-auto px-8 py-6">
              {/* ── Formulaire Créer / Modifier ── */}
              {(panel === "create" || panel === "edit") && (
                <form onSubmit={handleSubmit(onSubmit)} className="flex flex-col gap-5">
                  <Field label="Titre" error={errors.title?.message}>
                    <input
                      type="text"
                      placeholder="ex. INF-BACC"
                      className={inputCls}
                      {...register("title", { required: "Le titre est requis." })}
                    />
                  </Field>

                  <Field label="Nom du programme" error={errors.programName?.message}>
                    <input
                      type="text"
                      placeholder="ex. Baccalauréat en informatique"
                      className={inputCls}
                      {...register("programName", { required: "Le nom est requis." })}
                    />
                  </Field>

                  <Field label="Description" error={errors.descriptions?.message}>
                    <textarea
                      rows={3}
                      placeholder="Décrivez le programme..."
                      className={inputCls}
                      {...register("descriptions", { required: "La description est requise." })}
                    />
                  </Field>

                  <div className="grid grid-cols-2 gap-4">
                    <Field label="Niveau d'étude" error={errors.grade?.message}>
                      <select className={inputCls} {...register("grade", { required: "Le niveau est requis." })}>
                        <option value="" disabled>
                          Sélectionner
                        </option>
                        {GRADE_KEYS.map((g) => (
                          <option key={g} value={g}>
                            {gradeLabel(g)}
                          </option>
                        ))}
                      </select>
                    </Field>

                    <Field label="Département" error={errors.department?.message}>
                      <select
                        className={inputCls}
                        {...register("department", { required: "Le département est requis." })}
                      >
                        <option value="" disabled>
                          Sélectionner
                        </option>
                        {DEPARTMENTS.map((d) => (
                          <option key={d} value={d}>
                            {d}
                          </option>
                        ))}
                      </select>
                    </Field>
                  </div>

                  <Field label="Faculté" error={errors.faculty?.message}>
                    <select className={inputCls} {...register("faculty", { required: "La faculté est requise." })}>
                      <option value="" disabled>
                        Sélectionner
                      </option>
                      {FACULTIES.map((f) => (
                        <option key={f} value={f}>
                          {f}
                        </option>
                      ))}
                    </select>
                  </Field>

                  <div className="flex gap-3 pt-2">
                    <button
                      type="submit"
                      disabled={isLoading}
                      className="flex-1 bg-blue-800 hover:bg-blue-900 disabled:opacity-50 text-white font-medium rounded-lg py-2.5 text-sm transition-colors"
                    >
                      {isLoading
                        ? "Enregistrement..."
                        : panel === "create"
                          ? "Créer le programme"
                          : "Enregistrer les modifications"}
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

              {/* ── Confirmation suppression ── */}
              {panel === "delete" && selected && (
                <div className="flex flex-col gap-6">
                  <div className="bg-red-50 border border-red-200 rounded-xl p-5">
                    <p className="text-sm font-semibold text-red-800 mb-1">Confirmer la suppression</p>
                    <p className="text-sm text-red-700">
                      Vous êtes sur le point de supprimer le programme <strong>{selected.title}</strong> —{" "}
                      {selected.programName}. Cette action est irréversible.
                    </p>
                  </div>
                  <div className="bg-white border border-slate-200 rounded-xl p-5 flex flex-col gap-2">
                    <p className="text-xs text-slate-400 uppercase tracking-wide font-medium mb-1">Détails</p>
                    <p className="text-sm text-slate-700">
                      <span className="text-slate-400">Niveau :</span> {selected.grade}
                    </p>
                    <p className="text-sm text-slate-700">
                      <span className="text-slate-400">Faculté :</span> {selected.faculty}
                    </p>
                    <p className="text-sm text-slate-700">
                      <span className="text-slate-400">Département :</span> {selected.department}
                    </p>
                  </div>
                  <div className="flex gap-3">
                    <button
                      onClick={() => {
                        // TODO : brancher ton service de suppression ici
                        showAlert("success", `Programme "${selected.title}" supprimé.`);
                        setPrograms((prev) => prev.filter((p) => p.title !== selected.title));
                        closePanel();
                      }}
                      className="flex-1 bg-red-600 hover:bg-red-700 text-white font-medium rounded-lg py-2.5 text-sm transition-colors"
                    >
                      Confirmer la suppression
                    </button>
                    <button
                      onClick={closePanel}
                      className="px-4 border border-slate-200 hover:border-slate-300 text-slate-600 rounded-lg text-sm transition-colors"
                    >
                      Annuler
                    </button>
                  </div>
                </div>
              )}
            </div>
          </div>
        )}
      </main>
    </div>
  );
};

export default ProgramCreate;
