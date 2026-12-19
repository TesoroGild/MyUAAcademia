import Sidebar from "../../sidebar/sidebar";
import adminPicture from "../../../assets/img/Admin.jpg";
import { useCallback, useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import { HiX } from "react-icons/hi";
import { suspendEmployeeS, getEmployeesS } from "../../../services/employee.service";
import { useTableControls } from "../../../hooks/useTableControls";
import TablePagination from "../../../components/TablePagination";
import SearchInput from "../../../components/SearchInput";
import EmployeeContractPanel from "../../../components/EmployeeContractPanel";
import EmployeeCard from "./EmployeeCard";
import { STATUS_FILTERS, isAdminAccount, matchesStatus, statusOf } from "../../../utils/employee.util";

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
  const onDutyCount = employees.filter((e) => e.isOnDuty && !e.isSuspended && !isAdminAccount(e)).length;
  const suspendedCount = employees.filter((e) => e.isSuspended).length;
  const filtersOn = table.query || statusFilter !== "active" || !hideDemo || facultyFilter || deptFilter;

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
          <div className="px-8 py-4 shrink-0 flex flex-wrap items-center gap-3">
            <SearchInput
              value={table.query}
              onChange={table.setQuery}
              placeholder="Rechercher par code, nom, courriel ou poste"
            />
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
            {filtersOn && (
              <p className="text-xs text-slate-400 ml-auto">
                {table.total} résultat{table.total > 1 ? "s" : ""}
              </p>
            )}
          </div>

          {/* ── Cartes des employés ── */}
          <div className="px-8 pb-8">
            {table.total === 0 ? (
              <div className="flex items-center justify-center h-32 text-slate-400 text-sm">Aucun employé trouvé.</div>
            ) : (
              <>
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

      {/* Après une fin de contrat, le statut de l'employé a pu changer : on recharge la liste */}
      {contractOf && (
        <EmployeeContractPanel employee={contractOf} onClose={() => setContractOf(null)} onChanged={getEmployees} />
      )}
    </div>
  );
};

export default EmployeesList;
