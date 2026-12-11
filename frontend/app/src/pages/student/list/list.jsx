import Sidebar from "../../sidebar/sidebar";
import adminPicture from "../../../assets/img/Admin.jpg";
import StatusBadge from "../../../components/statusBadge";
import { useEffect, useMemo, useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import { HiSearch, HiX, HiExternalLink, HiExclamation } from "react-icons/hi";
import { getStudentsS } from "../../../services/user.service";
import { currentPrograms, facultyOptions, departmentOptions, matchesOrg } from "../../../utils/studentPrograms.util";

// Ordre d'affichage : les dossiers à traiter d'abord
const PRIORITY = { toProcess: 0, admitted: 1, refused: 2, none: 3 };

const FILTERS = [
  { key: "all", label: "Tous" },
  { key: "toProcess", label: "À traiter" },
  { key: "admitted", label: "Admis" },
  { key: "refused", label: "Refusé" },
  { key: "none", label: "Sans candidature" },
];

const StudentsList = ({ user }) => {
  const navigate = useNavigate();
  const location = useLocation();

  const [students, setStudents] = useState([]);
  const [search, setSearch] = useState("");
  // Le dashboard peut ouvrir la liste directement sur "À traiter" via navigate(..., { state: { filter: "toProcess" } })
  const [filter, setFilter] = useState(location.state?.filter ?? "all");
  const [isLoading, setIsLoading] = useState(true);
  const [faculty, setFaculty] = useState("");
  const [department, setDepartment] = useState("");

  useEffect(() => {
    const load = async () => {
      try {
        const res = await getStudentsS();
        setStudents(Array.isArray(res) ? res : (res?.students ?? []));
      } catch (e) {
        console.error(e);
      } finally {
        setIsLoading(false);
      }
    };
    load();
  }, []);

  // Filtre faculté / département : un étudiant correspond s'il a au moins un programme lié (candidature comprise)
  const faculties = useMemo(() => facultyOptions(students), [students]);
  const departments = useMemo(() => departmentOptions(students, faculty), [students, faculty]);
  const inOrg = useMemo(
    () => students.filter((s) => matchesOrg(s, { faculty, department })),
    [students, faculty, department],
  );

  const changeFaculty = (value) => {
    setFaculty(value);
    // Le département choisi n'appartient peut-être pas à la nouvelle faculté
    if (value && department && !departmentOptions(students, value).includes(department)) setDepartment("");
  };

  // Compteurs des onglets : calculés dans la faculté / le département choisis
  const counts = useMemo(() => {
    const c = { all: inOrg.length, toProcess: 0, admitted: 0, refused: 0, none: 0 };
    inOrg.forEach((s) => {
      if (c[s.dossierStatus] !== undefined) c[s.dossierStatus]++;
    });
    return c;
  }, [inOrg]);

  // Filtre + recherche + tri (à traiter d'abord, les plus anciennes candidatures en premier)
  const displayed = useMemo(() => {
    const term = search.trim().toUpperCase();
    return inOrg
      .filter((s) => filter === "all" || s.dossierStatus === filter)
      .filter(
        (s) =>
          !term ||
          s.permanentCode?.toUpperCase().includes(term) ||
          s.lastName?.toUpperCase().includes(term) ||
          s.firstName?.toUpperCase().includes(term),
      )
      .sort((a, b) => {
        const byStatus = (PRIORITY[a.dossierStatus] ?? 9) - (PRIORITY[b.dossierStatus] ?? 9);
        if (byStatus !== 0) return byStatus;
        if (a.dossierStatus === "toProcess" && a.appliedAt && b.appliedAt) {
          return new Date(a.appliedAt) - new Date(b.appliedAt);
        }
        return (a.lastName ?? "").localeCompare(b.lastName ?? "");
      });
  }, [inOrg, filter, search]);

  const openStudent = (code) => navigate(`/admin/student/${code}`);

  return (
    <div className="flex h-screen bg-slate-50 overflow-hidden">
      <Sidebar user={user} profilePic={adminPicture} />

      <main className="flex-1 flex flex-col overflow-hidden">
        {/* Top bar */}
        <div className="h-16 bg-white border-b border-slate-200 flex items-center justify-between px-8 shrink-0">
          <div>
            <p className="text-sm font-semibold text-slate-900">Liste des étudiants</p>
            <p className="text-xs text-slate-400">
              {counts.all} étudiant{counts.all > 1 ? "s" : ""}
            </p>
          </div>
          <div className="flex items-center gap-4 text-xs">
            <span className="flex items-center gap-1.5 text-amber-700">
              <span className="w-2 h-2 rounded-full bg-amber-500 inline-block" />
              {counts.toProcess} à traiter
            </span>
            <span className="flex items-center gap-1.5 text-green-700">
              <span className="w-2 h-2 rounded-full bg-green-500 inline-block" />
              {counts.admitted} admis
            </span>
            <span className="flex items-center gap-1.5 text-slate-400">
              <span className="w-2 h-2 rounded-full bg-slate-300 inline-block" />
              {counts.refused} refusé{counts.refused > 1 ? "s" : ""}
            </span>
          </div>
        </div>

        <div className="flex-1 overflow-y-auto">
          {/* Bandeau : action attendue de l'admin */}
          {counts.toProcess > 0 && filter !== "toProcess" && (
            <div className="mx-8 mt-6 flex items-center justify-between gap-4 bg-amber-50 border border-amber-200 rounded-xl px-5 py-3">
              <div className="flex items-center gap-3">
                <HiExclamation className="w-5 h-5 text-amber-600 shrink-0" />
                <p className="text-sm text-amber-900">
                  <span className="font-semibold">
                    {counts.toProcess} dossier{counts.toProcess > 1 ? "s" : ""}
                  </span>{" "}
                  en attente de décision.
                </p>
              </div>
              <button
                onClick={() => setFilter("toProcess")}
                className="text-xs font-semibold text-amber-800 underline hover:no-underline shrink-0"
              >
                Voir les dossiers à traiter
              </button>
            </div>
          )}

          {/* Filtres */}
          <div className="px-8 py-4 flex flex-wrap items-center gap-3">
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
                <button
                  onClick={() => setSearch("")}
                  className="absolute right-3 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-700"
                >
                  <HiX className="w-4 h-4" />
                </button>
              )}
            </div>

            <div className="flex gap-2 flex-wrap">
              {FILTERS.map((f) => (
                <button
                  key={f.key}
                  onClick={() => setFilter(f.key)}
                  className={`text-xs font-medium px-3 py-1.5 rounded-full border transition-colors ${
                    filter === f.key
                      ? "bg-blue-800 text-white border-blue-800"
                      : "bg-white text-slate-600 border-slate-200 hover:border-blue-700"
                  }`}
                >
                  {f.label} ({counts[f.key]})
                </button>
              ))}
            </div>

            <div className="flex gap-2">
              <select
                aria-label="Faculté"
                value={faculty}
                onChange={(e) => changeFaculty(e.target.value)}
                className="text-xs border border-slate-300 rounded-lg px-2.5 py-2 bg-white focus:outline-none focus:ring-2 focus:ring-blue-700"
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
                value={department}
                onChange={(e) => setDepartment(e.target.value)}
                className="text-xs border border-slate-300 rounded-lg px-2.5 py-2 bg-white focus:outline-none focus:ring-2 focus:ring-blue-700"
              >
                <option value="">Tous les départements</option>
                {departments.map((d) => (
                  <option key={d} value={d}>
                    {d}
                  </option>
                ))}
              </select>
            </div>

            {(search || filter !== "all" || faculty || department) && (
              <p className="text-xs text-slate-400 ml-auto">
                {displayed.length} résultat{displayed.length > 1 ? "s" : ""}
              </p>
            )}
          </div>

          {/* Table en lecture seule */}
          <div className="px-8 pb-8">
            {isLoading ? (
              <p className="text-sm text-slate-400">Chargement...</p>
            ) : displayed.length === 0 ? (
              <div className="flex items-center justify-center h-32 text-slate-400 text-sm">Aucun étudiant trouvé.</div>
            ) : (
              <div className="bg-white border border-slate-200 rounded-xl overflow-hidden">
                <table className="w-full text-sm">
                  <thead>
                    <tr className="border-b border-slate-100">
                      {["Code permanent", "Nom", "Prénom", "Programme(s)", "Email", "Dossier", ""].map((h) => (
                        <th
                          key={h}
                          className="text-left py-3 px-4 text-xs text-slate-400 font-medium uppercase tracking-wide whitespace-nowrap"
                        >
                          {h}
                        </th>
                      ))}
                    </tr>
                  </thead>
                  <tbody>
                    {displayed.map((s, i) => {
                      const c = s.counts ?? { total: 0, pending: 0 };
                      const treated = c.total - c.pending;
                      // Le ratio n'apparaît que s'il reste de l'ambiguïté : dossier partiellement traité
                      const partial = s.dossierStatus === "toProcess" && c.total > 1 && treated > 0;
                      return (
                        <tr
                          key={s.permanentCode}
                          onClick={() => openStudent(s.permanentCode)}
                          className={`border-b border-slate-50 last:border-0 hover:bg-slate-50 transition-colors cursor-pointer ${i % 2 === 1 ? "bg-slate-50/30" : ""}`}
                        >
                          <td className="py-3 px-4 font-mono text-xs font-bold text-slate-800">{s.permanentCode}</td>
                          <td className="py-3 px-4 font-medium text-slate-900">{s.lastName}</td>
                          <td className="py-3 px-4 text-slate-700">{s.firstName}</td>
                          <td className="py-3 px-4 text-xs text-slate-600">
                            {currentPrograms(s.programs).map((p) => (
                              <p key={p.title} title={`${p.faculty} · ${p.department}`}>
                                {p.title}
                              </p>
                            ))}
                            {currentPrograms(s.programs).length === 0 && <span className="text-slate-300">—</span>}
                          </td>
                          <td className="py-3 px-4 text-slate-500 text-xs">{s.professionalEmail ?? s.personalEmail}</td>
                          <td className="py-3 px-4">
                            <div className="flex items-center gap-2">
                              <StatusBadge status={s.dossierStatus} />
                              {partial && (
                                <span className="text-xs text-slate-400">
                                  {treated}/{c.total} traités
                                </span>
                              )}
                            </div>
                          </td>
                          <td className="py-3 px-4 text-right">
                            <span className="inline-flex items-center gap-1 text-xs font-medium text-blue-700">
                              <HiExternalLink className="w-3.5 h-3.5" />
                              Ouvrir
                            </span>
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

export default StudentsList;
