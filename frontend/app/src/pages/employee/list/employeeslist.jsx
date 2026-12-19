import Sidebar from "../../sidebar/sidebar";
import adminPicture from "../../../assets/img/Admin.jpg";
import { useCallback, useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import { HiAdjustments, HiChevronRight, HiUser, HiX } from "react-icons/hi";
import { suspendEmployeeS, getEmployeesS } from "../../../services/employee.service";
import { useTableControls } from "../../../hooks/useTableControls";
import TablePagination from "../../../components/TablePagination";
import SearchInput from "../../../components/SearchInput";
import EmployeeContractPanel from "../../../components/EmployeeContractPanel";
import EmployeeCard from "./EmployeeCard";
import EmployeeSheet from "./EmployeeSheet";
import { PHONE_QUERY, useMediaQuery } from "../../../hooks/useMediaQuery";
import {
  STATUS_DOT,
  STATUS_FILTERS,
  isAdminAccount,
  matchesStatus,
  positionOf,
  statusOf,
} from "../../../utils/employee.util";

const EMPLOYEE_SEARCH_KEYS = ["code", "lastName", "firstName", "professionalEmail", "job", "department"];

// Ordre du tri par statut : du plus « actif » au moins actif, l'admin à part
const STATUS_RANK = { onDuty: 1, grace: 2, offDuty: 3, suspended: 4, institutional: 5 };
const EMPLOYEE_SORT_VALUES = {
  name: (e) => `${e.lastName} ${e.firstName}`,
  status: (e) => STATUS_RANK[statusOf(e).key],
  department: (e) => e.department ?? e.faculty,
  since: (e) => e.dateOfTakingOffice,
};
const SORTS = [
  { value: "name", label: "Nom", sort: { key: "name", dir: "asc" } },
  { value: "status", label: "Statut", sort: { key: "status", dir: "asc" } },
  { value: "department", label: "Département", sort: { key: "department", dir: "asc" } },
  { value: "since", label: "Arrivée la plus récente", sort: { key: "since", dir: "desc" } },
];

const SELECT_CLS =
  "text-xs border border-slate-300 rounded-lg px-2.5 py-2 bg-white focus:outline-none focus:ring-2 focus:ring-blue-700";

const EmployeesList = ({ user }) => {
  const navigate = useNavigate();
  const [employees, setEmployees] = useState([]);
  const [statusFilter, setStatusFilter] = useState("active"); // par défaut : les comptes actifs
  const [hideDemo, setHideDemo] = useState(true); // par défaut : sans les comptes démo
  const [facultyFilter, setFacultyFilter] = useState("");
  const [deptFilter, setDeptFilter] = useState("");
  const [sortChoice, setSortChoice] = useState("name");
  const [loadingCode, setLoadingCode] = useState(null);
  const [error, setError] = useState(null);
  const [openMenu, setOpenMenu] = useState(null); // code de l'employé dont le menu est ouvert
  const [contractOf, setContractOf] = useState(null); // employé dont le panneau « Contrat » est ouvert
  // Téléphone : une ligne par employé, filtres repliés, actions dans un volet en bas de l'écran
  const isPhone = useMediaQuery(PHONE_QUERY);
  const [filtersOpen, setFiltersOpen] = useState(false);
  const [sheetCode, setSheetCode] = useState(null);

  // getEmployeesS ne lève pas d'exception : un échec renvoie { success: false, message } au lieu d'un tableau.
  // On l'affiche, sinon la page ressemble à une liste vraiment vide
  const getEmployees = useCallback(async () => {
    const list = await getEmployeesS();
    if (Array.isArray(list)) setEmployees(list);
    else setError(list?.message ?? "Impossible de charger les employés.");
  }, []);

  useEffect(() => {
    getEmployees();
  }, [getEmployees]);

  // Statut et comptes démo d'abord (ils décident des facultés et départements proposés), puis faculté et département
  const visible = useMemo(
    () => employees.filter((e) => matchesStatus(e, statusFilter) && !(hideDemo && e.isDemo)),
    [employees, statusFilter, hideDemo],
  );
  const byFaculty = useMemo(
    () => (facultyFilter ? visible.filter((e) => e.faculty === facultyFilter) : visible),
    [visible, facultyFilter],
  );
  const filtered = useMemo(
    () => (deptFilter ? byFaculty.filter((e) => e.department === deptFilter) : byFaculty),
    [byFaculty, deptFilter],
  );
  const table = useTableControls(filtered, {
    searchKeys: EMPLOYEE_SEARCH_KEYS,
    sortValues: EMPLOYEE_SORT_VALUES,
    initialSort: SORTS[0].sort,
  });

  // Les employés sans poste (l'admin) n'ont ni faculté ni département : ils n'apparaissent dans aucun choix
  const faculties = [...new Set(visible.map((e) => e.faculty).filter(Boolean))].sort();
  const departments = [...new Set(byFaculty.map((e) => e.department).filter(Boolean))].sort();

  const changeFaculty = (value) => {
    setFacultyFilter(value);
    if (value && deptFilter && !visible.some((e) => e.faculty === value && e.department === deptFilter))
      setDeptFilter("");
  };
  const changeSort = (value) => {
    setSortChoice(value);
    table.setSort(SORTS.find((s) => s.value === value).sort);
  };

  // suspendEmployeeS ne lève pas d'exception : un échec renvoie { success: false, code, message }
  const setSuspended = async (code, isSuspended) => {
    setLoadingCode(code);
    setError(null);
    const res = await suspendEmployeeS(code, isSuspended);
    setLoadingCode(null);
    if (res.success) setEmployees((list) => list.map((e) => (e.code === code ? { ...e, ...res.employee } : e)));
    else setError(res.message);
  };

  const closeMenu = useCallback(() => setOpenMenu(null), []);
  const closeSheet = useCallback(() => setSheetCode(null), []);
  const sheetEmp = employees.find((e) => e.code === sheetCode); // à jour après une suspension

  // Filtres actifs, en étiquettes qu'on retire d'un toucher (téléphone)
  const activeFilters = [
    statusFilter !== "all" && {
      key: "status",
      label: STATUS_FILTERS.find((f) => f.value === statusFilter).label,
      clear: () => setStatusFilter("all"),
    },
    hideDemo && { key: "demo", label: "Sans démo", clear: () => setHideDemo(false) },
    facultyFilter && { key: "faculty", label: facultyFilter, clear: () => changeFaculty("") },
    deptFilter && { key: "dept", label: deptFilter, clear: () => setDeptFilter("") },
  ].filter(Boolean);
  const onDutyCount = employees.filter((e) => e.isOnDuty && !e.isSuspended && !isAdminAccount(e)).length;
  const suspendedCount = employees.filter((e) => e.isSuspended).length;
  const filtersOn = table.query || statusFilter !== "active" || !hideDemo || facultyFilter || deptFilter;

  const filterControls = (
    <>
      <select
        aria-label="Statut"
        value={statusFilter}
        onChange={(e) => setStatusFilter(e.target.value)}
        className={SELECT_CLS}
      >
        {STATUS_FILTERS.map((f) => (
          <option key={f.value} value={f.value}>
            {f.label}
          </option>
        ))}
      </select>
      <select
        aria-label="Faculté"
        value={facultyFilter}
        onChange={(e) => changeFaculty(e.target.value)}
        className={SELECT_CLS}
      >
        <option value="">Toutes les facultés</option>
        {faculties.map((f) => (
          <option key={f} value={f}>
            {f}
          </option>
        ))}
      </select>
      <select
        aria-label="Département"
        value={deptFilter}
        onChange={(e) => setDeptFilter(e.target.value)}
        className={SELECT_CLS}
      >
        <option value="">Tous les départements</option>
        {departments.map((d) => (
          <option key={d} value={d}>
            {d} ({byFaculty.filter((e) => e.department === d).length})
          </option>
        ))}
      </select>
      <select
        aria-label="Trier par"
        value={sortChoice}
        onChange={(e) => changeSort(e.target.value)}
        className={SELECT_CLS}
      >
        {SORTS.map((s) => (
          <option key={s.value} value={s.value}>
            Trier : {s.label}
          </option>
        ))}
      </select>
      <label className="flex items-center gap-2 text-xs text-slate-600 cursor-pointer">
        <input
          type="checkbox"
          checked={hideDemo}
          onChange={(e) => setHideDemo(e.target.checked)}
          className="rounded border-slate-300 text-blue-800 focus:ring-blue-700"
        />
        Masquer les comptes démo
      </label>
    </>
  );

  return (
    <div className="flex h-screen bg-slate-50 overflow-hidden">
      <Sidebar user={user} profilePic={adminPicture} />

      <main className="flex-1 flex flex-col overflow-hidden">
        {/* Top bar */}
        <div className="h-16 bg-white border-b border-slate-200 flex items-center justify-between px-8 shrink-0">
          <div>
            <p className="text-sm font-semibold text-slate-900">Liste des employés</p>
            <p className="text-xs text-slate-400">{employees.length} employé(s)</p>
          </div>
          <div className="flex items-center gap-4">
            <div className="hidden sm:flex items-center gap-1.5 text-xs text-green-700">
              <span className="w-2 h-2 rounded-full bg-green-500 inline-block" />
              {onDutyCount} en poste
            </div>
            <div className="hidden sm:flex items-center gap-1.5 text-xs text-red-700">
              <span className="w-2 h-2 rounded-full bg-red-400 inline-block" />
              {suspendedCount} suspendu{suspendedCount > 1 ? "s" : ""}
            </div>
            <button
              onClick={() => navigate("/employee/employee/create")}
              className="flex items-center gap-2 bg-blue-800 hover:bg-blue-900 text-white text-sm font-medium px-4 py-2 rounded-lg transition-colors"
            >
              + Nouvel employé
            </button>
          </div>
        </div>

        <div className="flex-1 overflow-y-auto">
          {error && (
            <div
              role="alert"
              className="mx-8 mt-6 flex items-center justify-between gap-3 bg-red-50 border border-red-200 text-red-700 text-sm rounded-lg px-4 py-3"
            >
              <span>{error}</span>
              <button onClick={() => setError(null)} aria-label="Fermer" className="opacity-60 hover:opacity-100">
                <HiX className="w-4 h-4" />
              </button>
            </div>
          )}

          {/* ── Filtres ── */}
          <div className="px-4 sm:px-8 py-4 shrink-0 flex flex-wrap items-center gap-3">
            <SearchInput
              value={table.query}
              onChange={table.setQuery}
              placeholder="Rechercher par code, nom, courriel ou poste"
            />
            {isPhone ? (
              <button
                type="button"
                aria-expanded={filtersOpen}
                onClick={() => setFiltersOpen((o) => !o)}
                className="flex items-center gap-1.5 text-xs font-medium border border-slate-300 rounded-lg px-3 py-2 bg-white text-slate-700"
              >
                <HiAdjustments className="w-4 h-4" />
                Filtres
                {activeFilters.length > 0 && (
                  <span className="bg-blue-800 text-white rounded-full text-[10px] px-1.5">{activeFilters.length}</span>
                )}
              </button>
            ) : (
              filterControls
            )}
            {isPhone && filtersOpen && <div className="w-full flex flex-wrap items-center gap-3">{filterControls}</div>}
            {isPhone && activeFilters.length > 0 && (
              <div className="w-full flex flex-wrap gap-1.5">
                {activeFilters.map((f) => (
                  <button
                    key={f.key}
                    type="button"
                    onClick={f.clear}
                    aria-label={`Retirer le filtre ${f.label}`}
                    className="flex items-center gap-1 text-xs bg-blue-50 text-blue-700 rounded-full px-2.5 py-1"
                  >
                    {f.label} <HiX className="w-3 h-3" />
                  </button>
                ))}
              </div>
            )}
            {filtersOn && (
              <p className="text-xs text-slate-400 ml-auto">
                {table.total} résultat{table.total > 1 ? "s" : ""}
              </p>
            )}
          </div>

          {/* ── Cartes des employés ── */}
          <div className="px-4 sm:px-8 pb-8">
            {table.total === 0 ? (
              <div className="flex items-center justify-center h-32 text-slate-400 text-sm">Aucun employé trouvé.</div>
            ) : (
              <>
                {isPhone ? (
                  <ul className="bg-white border border-slate-200 rounded-xl divide-y divide-slate-100">
                    {table.pageRows.map((emp) => {
                      const status = statusOf(emp);
                      return (
                        <li key={emp.code}>
                          <button
                            type="button"
                            onClick={() => setSheetCode(emp.code)}
                            className="w-full flex items-center gap-3 px-3 py-3 text-left"
                          >
                            <span
                              className="w-10 h-10 rounded-full bg-slate-200 flex items-center justify-center shrink-0"
                              aria-hidden="true"
                            >
                              <HiUser className="w-6 h-6 text-slate-400" />
                            </span>
                            <span className="min-w-0 flex-1">
                              <span className="block font-semibold text-sm text-slate-900 truncate">
                                {emp.firstName} {emp.lastName}
                                {emp.isDemo && (
                                  <span className="ml-1.5 text-[10px] text-slate-400 uppercase">Démo</span>
                                )}
                              </span>
                              <span className="flex items-center gap-1.5 text-xs text-slate-500">
                                <span
                                  title={status.label}
                                  className={`w-2 h-2 rounded-full shrink-0 ${STATUS_DOT[status.tone]}`}
                                />
                                <span className="sr-only">{status.label} — </span>
                                <span className="truncate">
                                  {positionOf(emp)?.replace(" | ", " · ") ??
                                    (isAdminAccount(emp) ? "Administration" : "Aucun poste")}
                                </span>
                              </span>
                            </span>
                            <HiChevronRight className="w-4 h-4 text-slate-300 shrink-0" />
                          </button>
                        </li>
                      );
                    })}
                  </ul>
                ) : (
                  <div className="grid gap-5 grid-cols-[repeat(auto-fill,minmax(270px,1fr))]">
                    {table.pageRows.map((emp) => (
                      <EmployeeCard
                        key={emp.code}
                        emp={emp}
                        menuOpen={openMenu === emp.code}
                        onToggleMenu={() => setOpenMenu((c) => (c === emp.code ? null : emp.code))}
                        onCloseMenu={closeMenu}
                        onContract={() => {
                          setOpenMenu(null);
                          setContractOf(emp);
                        }}
                        onFile={() => navigate(`/employee/${emp.code}`)}
                        onSuspend={(isSuspended) => setSuspended(emp.code, isSuspended)}
                        toggling={loadingCode === emp.code}
                      />
                    ))}
                  </div>
                )}
                <div className="mt-5 bg-white border border-slate-200 rounded-xl">
                  <TablePagination
                    page={table.page}
                    pageCount={table.pageCount}
                    pageSize={table.pageSize}
                    total={table.total}
                    onPage={table.setPage}
                    onPageSize={table.setPageSize}
                    label="employé(s)"
                  />
                </div>
              </>
            )}
          </div>
        </div>
      </main>

      {isPhone && sheetEmp && (
        <EmployeeSheet
          emp={sheetEmp}
          onClose={closeSheet}
          onContract={() => {
            setSheetCode(null);
            setContractOf(sheetEmp);
          }}
          onFile={() => navigate(`/employee/${sheetEmp.code}`)}
          onSuspend={(isSuspended) => setSuspended(sheetEmp.code, isSuspended)}
          toggling={loadingCode === sheetEmp.code}
        />
      )}

      {/* Après une fin de contrat, le statut de l'employé a pu changer : on recharge la liste */}
      {contractOf && (
        <EmployeeContractPanel employee={contractOf} onClose={() => setContractOf(null)} onChanged={getEmployees} />
      )}
    </div>
  );
};

export default EmployeesList;
