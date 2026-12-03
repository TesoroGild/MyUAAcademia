import Sidebar from "../../sidebar/sidebar";
import adminPicture from "../../../assets/img/Admin.jpg";
import { Switch, Popconfirm } from "antd";
import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { HiSearch, HiX, HiExternalLink } from "react-icons/hi";
import { suspendEmployeeS, getEmployeesS } from "../../../services/employee.service";


const ROLE_BADGE = {
  admin:     "bg-purple-50 text-purple-700 border-purple-100",
  professor: "bg-blue-50 text-blue-700 border-blue-100",
  employee:  "bg-slate-100 text-slate-600 border-slate-200",
};

// Statut affiché : calculé par le back à partir des contrats (isOnDuty) et de la suspension
// Hors poste mais encore accès = fin de contrat, pendant les 30 jours de grâce
const isAdminAccount = (emp) => emp.userRole?.toLowerCase() === "admin";

const statusOf = (emp) => {
  // L'admin est un compte institutionnel, sans contrat : ni « en poste » ni « fin de contrat »
  if (isAdminAccount(emp)) return { label: "Compte institutionnel", cls: "bg-purple-50 text-purple-700 border-purple-100" };
  if (emp.isSuspended) return { label: "Suspendu", cls: "bg-red-50 text-red-700 border-red-100" };
  if (emp.isOnDuty)    return { label: "En poste", cls: "bg-green-50 text-green-700 border-green-100" };
  if (emp.hasAccess)   return { label: "Fin de contrat", cls: "bg-amber-50 text-amber-700 border-amber-100", hint: "Accès maintenu pendant le délai de grâce" };
  return { label: "Hors poste", cls: "bg-slate-100 text-slate-500 border-slate-200" };
};

const EmployeesList = ({ user }) => {
  const navigate = useNavigate();
  const [employees, setEmployees]                 = useState([]);
  const [filteredEmployees, setFilteredEmployees] = useState([]);
  const [search, setSearch]                       = useState("");
  const [deptFilter, setDeptFilter]               = useState("");
  const [loadingCode, setLoadingCode]             = useState(null);
  const [error, setError]                         = useState(null);

  useEffect(() => { getEmployees(); }, []);

  useEffect(() => {
    let list = employees;
    if (deptFilter) list = list.filter((e) => e.department === deptFilter);
    if (search)     list = list.filter((e) =>
      e.code?.toUpperCase().includes(search.toUpperCase())     ||
      e.lastName?.toUpperCase().includes(search.toUpperCase()) ||
      e.firstName?.toUpperCase().includes(search.toUpperCase())
    );
    setFilteredEmployees(list);
  }, [search, deptFilter, employees]);

  const getEmployees = async () => {
    try {
      const list = await getEmployeesS();
      setEmployees(Array.isArray(list) ? list : []);
    } catch (e) { console.error(e); }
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

  const departments    = [...new Set(employees.map((e) => e.department).filter(Boolean))].sort();
  const onDutyCount    = employees.filter((e) => e.isOnDuty && !e.isSuspended && !isAdminAccount(e)).length;
  const suspendedCount = employees.filter((e) => e.isSuspended).length;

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
            <div className="flex items-center gap-1.5 text-xs text-green-700">
              <span className="w-2 h-2 rounded-full bg-green-500 inline-block" />
              {onDutyCount} en poste
            </div>
            <div className="flex items-center gap-1.5 text-xs text-red-700">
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
            <div role="alert" className="mx-8 mt-6 flex items-center justify-between gap-3 bg-red-50 border border-red-200 text-red-700 text-sm rounded-lg px-4 py-3">
              <span>{error}</span>
              <button onClick={() => setError(null)} aria-label="Fermer" className="opacity-60 hover:opacity-100"><HiX className="w-4 h-4" /></button>
            </div>
          )}

          {/* ── Filtres ── */}
          <div className="px-8 py-4 shrink-0 flex flex-wrap items-center gap-3">
            <div className="relative">
              <HiSearch className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-400" />
              <input
                type="text"
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder="Rechercher par code, nom ou prénom..."
                className="pl-9 pr-8 py-2.5 text-sm border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-700 transition w-72 bg-white"
              />
              {search && (
                <button onClick={() => setSearch("")} className="absolute right-3 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-700">
                  <HiX className="w-4 h-4" />
                </button>
              )}
            </div>
            <div className="flex gap-2 flex-wrap">
              <button onClick={() => setDeptFilter("")}
                className={`text-xs font-medium px-3 py-1.5 rounded-full border transition-colors ${!deptFilter ? "bg-blue-800 text-white border-blue-800" : "bg-white text-slate-600 border-slate-200 hover:border-blue-700"}`}>
                Tous
              </button>
              {departments.map((d) => {
                const count = employees.filter((e) => e.department === d).length;
                return (
                  <button key={d} onClick={() => setDeptFilter(deptFilter === d ? "" : d)}
                    className={`text-xs font-medium px-3 py-1.5 rounded-full border transition-colors ${deptFilter === d ? "bg-blue-800 text-white border-blue-800" : "bg-white text-slate-600 border-slate-200 hover:border-blue-700"}`}>
                    {d} ({count})
                  </button>
                );
              })}
            </div>
            {(search || deptFilter) && (
              <p className="text-xs text-slate-400 ml-auto">{filteredEmployees.length} résultat{filteredEmployees.length > 1 ? "s" : ""}</p>
            )}
          </div>

          {/* ── Table des employés ── */}
          <div className="px-8 pb-8">
            {filteredEmployees.length === 0 ? (
              <div className="flex items-center justify-center h-32 text-slate-400 text-sm">
                Aucun employé trouvé.
              </div>
            ) : (
              <div className="bg-white border border-slate-200 rounded-xl overflow-hidden">
                <table className="w-full text-sm">
                  <thead>
                    <tr className="border-b border-slate-100">
                      {["Code", "Nom", "Prénom", "Email", "Poste", "Département / Faculté", "Statut", "Compte", "Dossier"].map((h) => (
                        <th key={h} className="text-left py-3 px-4 text-xs text-slate-400 font-medium uppercase tracking-wide whitespace-nowrap">{h}</th>
                      ))}
                    </tr>
                  </thead>
                  <tbody>
                    {filteredEmployees.map((emp, i) => {
                      const status     = statusOf(emp);
                      const isToggling = loadingCode === emp.code;
                      const isAdmin    = isAdminAccount(emp);
                      return (
                        <tr key={emp.code}
                          className={`border-b border-slate-50 last:border-0 hover:bg-slate-50 transition-colors cursor-pointer ${i % 2 === 1 ? "bg-slate-50/30" : ""}`}
                          onClick={() => navigate(`/employee/${emp.code}`)}>
                          <td className="py-3 px-4 font-mono text-xs font-bold text-slate-800">{emp.code}</td>
                          <td className="py-3 px-4 font-medium text-slate-900">{emp.lastName}</td>
                          <td className="py-3 px-4 text-slate-700">{emp.firstName}</td>
                          <td className="py-3 px-4 text-slate-500 text-xs">{emp.professionalEmail}</td>
                          <td className="py-3 px-4">
                            <span className={`text-xs font-medium border px-2 py-0.5 rounded-full ${ROLE_BADGE[emp.userRole?.toLowerCase()] ?? ROLE_BADGE.employee}`}>
                              {emp.job || emp.userRole}
                            </span>
                          </td>
                          <td className="py-3 px-4">
                            <p className="text-xs text-slate-600">{emp.faculty}</p>
                            <p className="text-xs text-slate-400">{emp.department}</p>
                          </td>
                          <td className="py-3 px-4">
                            <span title={status.hint} className={`text-xs font-medium border px-2 py-0.5 rounded-full whitespace-nowrap ${status.cls}`}>
                              {status.label}
                            </span>
                          </td>
                          <td className="py-3 px-4" onClick={(e) => e.stopPropagation()}>
                            {/* Compte admin institutionnel : jamais suspendu */}
                            <div className="flex items-center gap-2" title={isAdmin ? "Le compte admin ne peut pas être suspendu" : undefined}>
                              {emp.isSuspended ? (
                                <Switch checked={false} loading={isToggling} size="small" aria-label={`Réactiver ${emp.code}`}
                                  onChange={() => setSuspended(emp.code, false)} />
                              ) : (
                                <Popconfirm
                                  title="Suspendre ce compte ?"
                                  description="L'employé n'aura plus accès à MyUA."
                                  okText="Suspendre" cancelText="Annuler" okButtonProps={{ danger: true }}
                                  onConfirm={() => setSuspended(emp.code, true)}
                                  disabled={isAdmin}
                                >
                                  <Switch checked loading={isToggling} size="small" disabled={isAdmin} aria-label={`Suspendre ${emp.code}`} />
                                </Popconfirm>
                              )}
                              <span className={`text-xs font-medium ${emp.isSuspended ? "text-red-700" : "text-green-700"}`}>
                                {emp.isSuspended ? "Suspendu" : "Actif"}
                              </span>
                            </div>
                          </td>
                          <td className="py-3 px-4" onClick={(e) => e.stopPropagation()}>
                            <button onClick={() => navigate(`/employee/${emp.code}`)}
                              className="flex items-center gap-1 text-xs font-medium text-blue-700 hover:text-blue-900 transition-colors">
                              <HiExternalLink className="w-3.5 h-3.5" />
                              Ouvrir
                            </button>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>
      </main>
    </div>
  );
};

export default EmployeesList;