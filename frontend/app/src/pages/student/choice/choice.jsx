import { useCallback, useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import { HiAcademicCap, HiCheck, HiClock, HiExclamation, HiPlus, HiRefresh } from "react-icons/hi";
import Sidebar from "../../sidebar/sidebar";
import logo from "../../../assets/img/UA_Logo2.jpg";
import userPicture from "../../../assets/img/User_Icon.png";
import StatusBadge from "../../../components/statusBadge";
import { PROGRAM_STATUS } from "../../../utils/programStatus.util";
import { getMyApplicationsS, respondToApplicationsS } from "../../../services/program.service";
import { gradeLabel } from "../../../utils/grades.utill";
import { logoutS } from "../../../services/auth.service";

// Règle du back (3 candidatures vivantes max) : ici pour l'affichage seulement, le back reste juge
const MAX_LIVE_APPLICATIONS = 3;

// Les admissions à traiter remontent en premier
const ORDER = { Accepted: 0, Pending: 1, Enrolled: 2, Refused: 3, Declined: 4 };

const BANNERS = {
  none: {
    icon: HiAcademicCap,
    cls: "bg-slate-50 border-slate-200 text-slate-800",
    title: "Choisissez vos programmes",
    text: "Vous n'avez pas encore postulé à un programme. Sélectionnez ceux qui vous intéressent pour que votre dossier soit étudié.",
  },
  waiting: {
    icon: HiClock,
    cls: "bg-amber-50 border-amber-200 text-amber-900",
    title: "Votre dossier est en cours d'étude",
    text: "Notre équipe examine vos candidatures. Vous pouvez vérifier l'avancement à tout moment, sans vous reconnecter.",
  },
  choosing: {
    icon: HiAcademicCap,
    cls: "bg-blue-50 border-blue-200 text-blue-900",
    title: "Félicitations, vous êtes admis",
    text: "Répondez à une admission pour accéder à votre espace étudiant. Vous pourrez répondre aux autres plus tard.",
  },
  pendingResponse: {
    icon: HiAcademicCap,
    cls: "bg-blue-50 border-blue-200 text-blue-900",
    title: "Une admission attend votre réponse",
    text: "Vous pouvez répondre dès maintenant ou plus tard, programme par programme.",
  },
  refused: {
    icon: HiExclamation,
    cls: "bg-slate-100 border-slate-200 text-slate-800",
    title: "Votre dossier n'a pas été retenu",
    text: "Aucune de vos candidatures n'est en cours. Vous pouvez postuler à un autre programme.",
  },
};

const ProgramChoice = ({ user, refreshUser }) => {
  const navigate = useNavigate();
  const isActive = user?.phase === "active";

  const [programs, setPrograms] = useState([]);
  const [decisions, setDecisions] = useState({}); // { [title]: "Enrolled" | "Declined" }
  const [confirming, setConfirming] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [isRefreshing, setIsRefreshing] = useState(false);
  const [error, setError] = useState(null);

  const load = useCallback(async () => {
    try {
      const res = await getMyApplicationsS();
      if (res.success) setPrograms(res.programs);
      else setError(res.message ?? "Impossible de charger vos candidatures.");
    } catch (e) {
      console.error(e);
      setError(e.response?.data?.message ?? "Impossible de charger vos candidatures.");
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  const sorted = useMemo(
    () => [...programs].sort((a, b) => (ORDER[a.status] ?? 9) - (ORDER[b.status] ?? 9)),
    [programs],
  );

  // ── Valeurs dérivées ───────────────────────────────────────────────────────
  const accepted = sorted.filter((p) => p.status === PROGRAM_STATUS.Accepted);
  const liveCount = programs.filter((p) =>
    [PROGRAM_STATUS.Pending, PROGRAM_STATUS.Accepted, PROGRAM_STATUS.Enrolled].includes(p.status),
  ).length;
  const canApply = liveCount < MAX_LIVE_APPLICATIONS;

  const decided = Object.entries(decisions);
  const enrolledCount = decided.filter(([, s]) => s === PROGRAM_STATUS.Enrolled).length;
  const declinedCount = decided.length - enrolledCount;

  // Même règle que le back : après l'appel, il doit rester au moins une voie
  // (Enrolled, Accepted sans réponse ou Pending). Sinon on bloque avant l'appel.
  const remainingPaths = programs.filter((p) => {
    if (p.status === PROGRAM_STATUS.Accepted) return decisions[p.title] !== PROGRAM_STATUS.Declined;
    return p.status === PROGRAM_STATUS.Enrolled || p.status === PROGRAM_STATUS.Pending;
  }).length;
  const noPathLeft = remainingPaths === 0;

  let banner = null;
  if (!isLoading) {
    if (accepted.length > 0) banner = isActive ? BANNERS.pendingResponse : BANNERS.choosing;
    else if (!isActive && programs.some((p) => p.status === PROGRAM_STATUS.Pending)) banner = BANNERS.waiting;
    else if (!isActive && programs.length > 0) banner = BANNERS.refused;
    else if (!isActive) banner = BANNERS.none;
  }

  // ── Actions ────────────────────────────────────────────────────────────────
  const decide = (title, status) =>
    setDecisions((d) => {
      const next = { ...d };
      if (next[title] === status)
        delete next[title]; // reclic = on annule le choix
      else next[title] = status;
      return next;
    });

  const checkStatus = async () => {
    setIsRefreshing(true);
    setError(null);
    try {
      await refreshUser();
      await load();
    } catch {
      setError("Impossible de contacter le serveur.");
    } finally {
      setIsRefreshing(false);
    }
  };

  const submit = async () => {
    setIsSaving(true);
    setError(null);
    const wasActive = isActive;
    try {
      const payload = { decisions: decided.map(([title, status]) => ({ title, status })) };
      const res = await respondToApplicationsS(payload);
      if (res.success) {
        await refreshUser(); // le back renvoie la phase à jour
        if (!wasActive && enrolledCount > 0) {
          navigate("/studentspace", { replace: true }); // première inscription : on entre dans l'espace
          return;
        }
        setDecisions({});
        setConfirming(false);
        await load();
      } else {
        setError(res.message ?? "Vos réponses n'ont pas pu être enregistrées.");
        setConfirming(false);
      }
    } catch (e) {
      // axios lève une exception sur les 400/404/409 : le message du back est affichable tel quel
      setError(e.response?.data?.message ?? "Impossible de contacter le serveur. Veuillez réessayer.");
      setConfirming(false);
    } finally {
      setIsSaving(false);
    }
  };

  // Remplace par ta fonction de déconnexion existante (celle de la Sidebar) si elle appelle le back
  const logout = async () => {
    try {
      const result = await logoutS();
      if (result.success) {
        localStorage.clear();
        window.location.assign("/login/user");
      }
    } catch (e) {
      console.error(e);
    }
  };

  // ── Contenu commun (avec ou sans Sidebar) ──────────────────────────────────
  const content = (
    <div className="flex flex-col gap-5">
      {banner && (
        <div className={`flex items-start gap-3 border rounded-xl px-5 py-4 ${banner.cls}`}>
          <banner.icon className="w-5 h-5 shrink-0 mt-0.5" />
          <div>
            <p className="text-sm font-semibold">{banner.title}</p>
            <p className="text-sm mt-0.5 opacity-90">{banner.text}</p>
          </div>
        </div>
      )}

      {error && (
        <div className="flex items-center gap-2 bg-red-50 border border-red-200 text-red-700 rounded-xl px-4 py-3 text-sm">
          <HiExclamation className="w-4 h-4 shrink-0" />
          {error}
        </div>
      )}

      <div className="flex items-center justify-between gap-3 flex-wrap">
        <h2 className="text-xs font-semibold text-slate-400 uppercase tracking-widest">Mes candidatures</h2>
        <div className="flex items-center gap-2">
          <button
            onClick={checkStatus}
            disabled={isRefreshing}
            className="flex items-center gap-1.5 border border-slate-200 hover:border-blue-700 hover:text-blue-800 text-slate-600 text-xs font-medium px-3 py-2 rounded-lg transition-colors disabled:opacity-50"
          >
            <HiRefresh className={`w-3.5 h-3.5 ${isRefreshing ? "animate-spin" : ""}`} />
            Actualiser
          </button>
          {!isLoading &&
            (canApply ? (
              <button
                onClick={() => navigate("/applications/apply")}
                className="flex items-center gap-1.5 bg-blue-800 hover:bg-blue-900 text-white text-xs font-medium px-3 py-2 rounded-lg transition-colors"
              >
                <HiPlus className="w-3.5 h-3.5" />
                {programs.length === 0 ? "Choisir mes programmes" : "Postuler à un programme"}
              </button>
            ) : (
              <span className="text-xs text-slate-400">{MAX_LIVE_APPLICATIONS} candidatures en cours maximum</span>
            ))}
        </div>
      </div>

      {isLoading ? (
        <p className="text-sm text-slate-400">Chargement...</p>
      ) : programs.length === 0 ? (
        <div className="border border-dashed border-slate-300 rounded-xl px-5 py-8 text-center text-sm text-slate-400">
          Aucune candidature pour le moment.
        </div>
      ) : (
        <div className="grid sm:grid-cols-2 gap-4">
          {sorted.map((p) => {
            const isAccepted = p.status === PROGRAM_STATUS.Accepted;
            const choice = decisions[p.title];
            return (
              <div
                key={p.title}
                className={`border rounded-xl p-4 transition-colors ${
                  choice === PROGRAM_STATUS.Enrolled
                    ? "border-green-300 bg-green-50"
                    : choice === PROGRAM_STATUS.Declined
                      ? "border-slate-300 bg-slate-100"
                      : isAccepted
                        ? "border-blue-300 bg-blue-50/50"
                        : p.status === PROGRAM_STATUS.Refused
                          ? "border-slate-200 bg-slate-50"
                          : "border-slate-200 bg-white"
                }`}
              >
                <div className="flex items-start justify-between gap-2">
                  <div className="min-w-0">
                    <p className="text-sm font-semibold text-slate-900">{p.title}</p>
                    <p className="text-xs text-slate-500 mt-0.5">{p.programName}</p>
                  </div>
                  <StatusBadge status={choice ?? p.status} />
                </div>
                <p className="text-xs text-slate-400 mt-2">
                  {gradeLabel(p.grade)} · {p.faculty}
                </p>

                {p.status === PROGRAM_STATUS.Refused && p.refusalReason && (
                  <p className="text-xs text-red-600 mt-2">Motif : {p.refusalReason}</p>
                )}

                {isAccepted && (
                  <div className="flex gap-2 mt-3">
                    <button
                      type="button"
                      onClick={() => decide(p.title, PROGRAM_STATUS.Declined)}
                      className={`flex-1 py-2 rounded-lg text-xs font-medium border transition-colors ${
                        choice === PROGRAM_STATUS.Declined
                          ? "bg-slate-600 text-white border-slate-600"
                          : "bg-white text-slate-500 border-slate-200 hover:border-slate-400"
                      }`}
                    >
                      Décliner
                    </button>
                    <button
                      type="button"
                      onClick={() => decide(p.title, PROGRAM_STATUS.Enrolled)}
                      className={`flex-1 flex items-center justify-center gap-1 py-2 rounded-lg text-xs font-medium border transition-colors ${
                        choice === PROGRAM_STATUS.Enrolled
                          ? "bg-green-600 text-white border-green-600"
                          : "bg-white text-slate-500 border-slate-200 hover:border-green-400"
                      }`}
                    >
                      {choice === PROGRAM_STATUS.Enrolled && <HiCheck className="w-3.5 h-3.5" />}
                      Suivre ce programme
                    </button>
                  </div>
                )}
              </div>
            );
          })}
        </div>
      )}

      {/* Réponses aux admissions */}
      {!isLoading && accepted.length > 0 && (
        <div className="bg-white border border-slate-200 rounded-xl p-5">
          {!confirming ? (
            <div className="flex items-center justify-between gap-4 flex-wrap">
              <div>
                <p className="text-sm text-slate-600">
                  {decided.length === 0
                    ? "Répondez à au moins une admission. Les autres pourront attendre."
                    : `${enrolledCount} à suivre, ${declinedCount} à décliner.`}
                </p>
                {noPathLeft && (
                  <p className="text-xs text-red-600 mt-1">
                    Vous ne pouvez pas décliner votre dernière candidature en cours.
                  </p>
                )}
              </div>
              <button
                onClick={() => setConfirming(true)}
                disabled={decided.length === 0 || noPathLeft}
                className="bg-blue-800 hover:bg-blue-900 disabled:opacity-40 disabled:cursor-not-allowed text-white text-sm font-medium px-5 py-2.5 rounded-lg transition-colors"
              >
                Enregistrer mes réponses
              </button>
            </div>
          ) : (
            <div className="flex flex-col gap-3">
              <p className="text-sm text-slate-800">
                {enrolledCount > 0 && (
                  <>
                    Vous suivrez <span className="font-semibold">{enrolledCount}</span> programme
                    {enrolledCount > 1 ? "s" : ""}.{" "}
                  </>
                )}
                {declinedCount > 0 && (
                  <>
                    Vous déclinerez <span className="font-semibold">{declinedCount}</span> admission
                    {declinedCount > 1 ? "s" : ""}.{" "}
                  </>
                )}
                Ces réponses sont définitives.
              </p>
              <div className="flex gap-3">
                <button
                  onClick={() => setConfirming(false)}
                  disabled={isSaving}
                  className="border border-slate-200 hover:border-slate-300 text-slate-600 text-sm font-medium px-5 py-2.5 rounded-lg transition-colors"
                >
                  Retour
                </button>
                <button
                  onClick={submit}
                  disabled={isSaving}
                  className="bg-blue-800 hover:bg-blue-900 disabled:opacity-50 text-white text-sm font-medium px-5 py-2.5 rounded-lg transition-colors"
                >
                  {isSaving ? "Enregistrement..." : "Oui, confirmer"}
                </button>
              </div>
            </div>
          )}
        </div>
      )}
    </div>
  );

  // Étudiant actif : même page, mais dans l'espace étudiant (avec Sidebar)
  if (isActive) {
    return (
      <div className="flex h-screen bg-slate-50 overflow-hidden">
        <Sidebar user={user} profilePic={userPicture} />
        <main className="flex-1 overflow-y-auto">
          <div className="h-16 bg-white border-b border-slate-200 flex items-center px-8 sticky top-0 z-10">
            <div>
              <p className="text-sm font-semibold text-slate-900">Mes candidatures</p>
              <p className="text-xs text-slate-400">Suivi de vos demandes d&apos;admission</p>
            </div>
          </div>
          <div className="p-8 max-w-4xl">{content}</div>
        </main>
      </div>
    );
  }

  // Étudiant pas encore actif : page seule, sans navigation vers l'espace étudiant
  return (
    <div className="min-h-screen bg-slate-50">
      <header className="bg-white border-b border-slate-200 sticky top-0 z-10">
        <div className="max-w-4xl mx-auto px-6 h-16 flex items-center justify-between">
          <div className="flex items-center gap-3">
            <img src={logo} alt="UA Logo" className="h-8 w-auto object-contain" />
            <span className="font-semibold text-slate-800 text-sm uppercase tracking-wide hidden sm:block">
              MyUA Academia — Mes candidatures
            </span>
          </div>
          <div className="flex items-center gap-4">
            <span className="text-xs text-slate-500 hidden sm:block">
              {user?.firstName} {user?.lastName}
            </span>
            <button onClick={logout} className="text-xs text-slate-400 hover:text-slate-700 transition-colors">
              Se déconnecter
            </button>
          </div>
        </div>
      </header>
      <main className="max-w-4xl mx-auto px-6 py-8">{content}</main>
    </div>
  );
};

export default ProgramChoice;
