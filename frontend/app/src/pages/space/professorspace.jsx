import "./space.css";
import Sidebar from "../sidebar/sidebar";
import { useEffect, useMemo, useState } from "react";
import { HiPencilAlt, HiEye } from "react-icons/hi";
import { RiGraduationCapFill } from "react-icons/ri";
import profPicture from "../../assets/img/Professor.jpg";
import { Link } from "react-router-dom";
import { getLastStartedSession, getSessionAt, getUpcomingSessions, sessionLabel } from "../../utils/sessions.util";
import { getProfCourseS } from "../../services/course.service";
import { getStudentsInProgramS } from "../../services/user.service";
import { coursesOfSession, dashboardTotals, gradingStatus } from "../../utils/professorDashboard.util";
import FloatingAlert from "../../components/FloatingAlert";

// Un chiffre inconnu (chargement en échec) s'affiche « — » plutôt qu'un zéro faux
const show = (n) => (n === null || n === undefined ? "—" : n);

const StatCard = ({ label, value, hint, highlight = false }) => (
  <div className={`bg-white border rounded-xl p-5 ${highlight ? "border-blue-200" : "border-slate-200"}`}>
    <span className="text-xs text-slate-400 uppercase tracking-wide font-medium">{label}</span>
    <p className={`text-2xl font-bold mt-1 ${highlight ? "text-blue-800" : "text-slate-900"}`}>{show(value)}</p>
    <span className="text-xs text-slate-400">{hint}</span>
  </div>
);

const ProfessorSpace = ({ user }) => {
  const firstName = user?.firstName ?? "Professeur";
  // Dernière session commencée (règle du back) : pendant les vacances, le prof saisit encore les notes de la
  // session qui vient de finir. L'en-tête annonce alors la suivante.
  const session = useMemo(() => getLastStartedSession(new Date()), []);
  const headerLabel = useMemo(() => {
    const now = new Date();
    if (getSessionAt(now)) return `Session ${sessionLabel(session)}`;
    return `Session ${sessionLabel(session)} (terminée) · Prochaine : ${sessionLabel(getUpcomingSessions(now, 1)[0])}`;
  }, [session]);

  // [{ course, status: { students, missing } }]
  const [rows, setRows] = useState([]);
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState(null);

  useEffect(() => {
    if (!user?.code) return;
    const load = async () => {
      setIsLoading(true);
      const res = await getProfCourseS(user.code);
      if (!res.success) {
        setLoadError(res.message ?? "Impossible de charger vos cours.");
        setRows([]);
        setIsLoading(false);
        return;
      }

      const mine = coursesOfSession(res.courses, session);
      // Un prof a peu de séances : une requête par séance pour ses étudiants et leurs notes
      const results = await Promise.all(mine.map((c) => getStudentsInProgramS(c.id)));
      setRows(
        mine.map((course, i) => ({ course, status: gradingStatus(results[i].success ? results[i].students : null) })),
      );
      const failed = results.find((r) => !r.success);
      setLoadError(failed ? (failed.message ?? "Impossible de charger les étudiants d'un cours.") : null);
      setIsLoading(false);
    };
    load();
  }, [user, session]);

  const totals = dashboardTotals(rows.map((r) => r.status));

  return (
    <div className="flex h-screen bg-slate-50 overflow-hidden">
      <Sidebar user={user} profilePic={profPicture} />

      <main className="flex-1 overflow-y-auto">
        {/* Top bar */}
        <div className="h-16 bg-white border-b border-slate-200 flex items-center px-8 sticky top-0 z-10">
          <div>
            <p className="text-sm font-semibold text-slate-900">Bonjour, {firstName} 👋</p>
            <p className="text-xs text-slate-400">{headerLabel}</p>
          </div>
        </div>

        {loadError && <FloatingAlert type="error" message={loadError} onClose={() => setLoadError(null)} />}

        <div className="p-6 pb-24 lg:p-8 flex flex-col gap-8">
          {isLoading ? (
            <p className="text-sm text-slate-400">Chargement...</p>
          ) : rows.length === 0 ? (
            <div className="bg-white border border-slate-200 rounded-xl p-8 text-center">
              <p className="text-sm text-slate-500">Aucun cours pour la session {sessionLabel(session)}.</p>
            </div>
          ) : (
            <>
              {/* ── Chiffres de la session ── */}
              <div className="grid sm:grid-cols-3 gap-4">
                <StatCard label="Cours dispensés" value={totals.courses} hint={sessionLabel(session)} />
                <StatCard label="Étudiants encadrés" value={totals.students} hint="tous cours confondus" />
                <StatCard label="Notes à saisir" value={totals.missing} hint="entrées manquantes" highlight />
              </div>

              {/* ── Cours ── */}
              <section>
                <h2 className="text-sm font-semibold text-slate-500 uppercase tracking-wide mb-4">Mes cours</h2>
                <div className="flex flex-col gap-4">
                  {rows.map(({ course, status }) => {
                    const graded = status.students === null ? null : status.students - status.missing;
                    const progress = status.students ? Math.round((graded / status.students) * 100) : 0;
                    const allGraded = status.students !== null && status.missing === 0;

                    return (
                      <div
                        key={course.id}
                        className="bg-white border border-slate-200 rounded-xl p-6 flex flex-col gap-4"
                      >
                        <div className="flex items-start justify-between gap-4">
                          <div className="flex items-start gap-3">
                            <div className="w-9 h-9 rounded-lg bg-blue-50 border border-blue-100 flex items-center justify-center text-blue-700 shrink-0">
                              <RiGraduationCapFill className="w-4 h-4" aria-hidden="true" />
                            </div>
                            <div>
                              <p className="text-sm font-semibold text-slate-900">{course.courseSigle}</p>
                              <p className="text-xs text-slate-400">
                                {course.programTitle} · {course.jours} {course.startTime}–{course.endTime} · Salle{" "}
                                {course.classeName}
                              </p>
                            </div>
                          </div>
                          <span className="text-xs text-slate-400 shrink-0">{show(status.students)} étudiants</span>
                        </div>

                        {/* Barre de progression des notes */}
                        <div>
                          <div className="flex justify-between text-xs text-slate-400 mb-1.5">
                            <span>Notes saisies</span>
                            <span>
                              {show(graded)} / {show(status.students)}
                            </span>
                          </div>
                          <div className="w-full bg-slate-100 rounded-full h-1.5">
                            <div
                              className={`h-1.5 rounded-full transition-all ${allGraded ? "bg-green-500" : "bg-blue-700"}`}
                              style={{ width: `${progress}%` }}
                            />
                          </div>
                        </div>

                        <div className="flex gap-2 pt-1">
                          <Link
                            to="/professor/grades"
                            state={{ classeCourse: course }}
                            className="flex items-center gap-1.5 text-xs font-medium bg-blue-800 hover:bg-blue-900 text-white px-3 py-2 rounded-lg transition-colors"
                          >
                            <HiPencilAlt className="w-3.5 h-3.5" aria-hidden="true" />
                            Saisir les notes
                          </Link>
                          <Link
                            to="/professor/courses"
                            state={{ classeCourse: course }}
                            className="flex items-center gap-1.5 text-xs font-medium border border-slate-200 hover:border-blue-700 hover:text-blue-800 text-slate-600 px-3 py-2 rounded-lg transition-colors"
                          >
                            <HiEye className="w-3.5 h-3.5" aria-hidden="true" />
                            Voir les étudiants
                          </Link>
                        </div>
                      </div>
                    );
                  })}
                </div>
              </section>
            </>
          )}
        </div>
      </main>
    </div>
  );
};

export default ProfessorSpace;
