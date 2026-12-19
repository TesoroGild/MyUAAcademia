import Sidebar from "../../sidebar/sidebar";
import adminPicture from "../../../assets/img/Admin.jpg";
import { useCallback, useEffect, useMemo, useState } from "react";
import { useForm } from "react-hook-form";
import { HiCheck, HiPlus } from "react-icons/hi";
import {
  createClasseCourseS,
  getClassesCoursesS,
  getClassroomsS,
  getCoursesS,
  getProgramCoursesS,
} from "../../../services/course.service";
import { getProgramsS } from "../../../services/program.service";
import { SESSIONS } from "../../../utils/sessions.util";
import SessionCopyPanel from "./sessioncopypanel";
import { overlaps } from "../../../utils/planning.util";
import FloatingAlert from "../../../components/FloatingAlert";
import { listOrError } from "../../../utils/listResult.util";

// ── Helpers ───────────────────────────────────────────────────────────────────
const inputCls =
  "border border-slate-300 rounded-lg px-3 py-2.5 text-sm text-slate-900 focus:outline-none focus:ring-2 focus:ring-blue-700 focus:border-transparent transition w-full bg-white";

const Field = ({ label, error, children }) => (
  <div className="flex flex-col gap-1.5">
    <label className="text-xs font-semibold text-slate-500 uppercase tracking-wide">{label}</label>
    {children}
    {error && <p className="text-xs text-red-600">{error}</p>}
  </div>
);

const JOURS = ["Lundi", "Mardi", "Mercredi", "Jeudi", "Vendredi"];
const HEURES_DEBUT = [
  "09:00",
  "09:30",
  "10:00",
  "10:30",
  "11:00",
  "13:00",
  "13:30",
  "14:00",
  "15:00",
  "16:00",
  "18:00",
  "19:00",
  "20:00",
];
const HEURES_FIN = [
  "10:30",
  "11:00",
  "12:00",
  "12:30",
  "14:30",
  "15:00",
  "15:30",
  "16:00",
  "17:00",
  "19:30",
  "20:00",
  "21:00",
  "21:30",
];
const currentYear = new Date().getFullYear();

// ── Résumé d'une séance planifiée ─────────────────────────────────────────────
const SeanceCard = ({ seance }) => (
  <div className="bg-white border border-green-200 rounded-xl p-4 flex items-start gap-4">
    <div className="w-8 h-8 rounded-full bg-green-100 flex items-center justify-center shrink-0">
      <HiCheck className="w-4 h-4 text-green-600" />
    </div>
    <div className="min-w-0">
      <p className="text-sm font-semibold text-slate-900">{seance.courseSigle}</p>
      <p className="text-xs text-slate-500 mt-0.5">
        {seance.sessionCourse} {seance.yearCourse} · {seance.jours} · {seance.startTime}–{seance.endTime}
      </p>
      <p className="text-xs text-slate-400">{seance.classeName}</p>
    </div>
  </div>
);

// Session → colonne du cours qui dit s'il y est offert
const SESSION_FLAG = { Hiver: "winter", Été: "summer", Automne: "autumn" };

// ── Page principale ───────────────────────────────────────────────────────────
const CourseCreate = ({ user }) => {
  const [programs, setPrograms] = useState([]);
  const [courses, setCourses] = useState([]); // tout le catalogue, chargé une seule fois
  const [programSigles, setProgramSigles] = useState(null); // sigles du programme choisi (filtre facultatif)
  const [classrooms, setClassrooms] = useState([]);
  const [classCourses, setClassCourses] = useState([]);
  const [session, setSession] = useState("");
  const [programTitle, setProgramTitle] = useState("");
  const [alert, setAlert] = useState(null);
  const [isLoading, setIsLoading] = useState(false);
  const [recentSeances, setRecentSeances] = useState([]); // séances ajoutées cette session

  const {
    register,
    handleSubmit,
    reset,
    setValue,
    getValues,
    watch,
    formState: { errors },
  } = useForm({
    defaultValues: {
      yearCourse: "",
      classeName: "",
      courseSigle: "",
      jours: "",
      horaire: "",
      startTime: "",
      endTime: "",
    },
  });

  const watchYear = watch("yearCourse");
  const watchCourse = watch("courseSigle");
  const watchJour = watch("jours");
  const watchStart = watch("startTime");
  const watchEnd = watch("endTime");
  const watchHoraire = watchStart && watchEnd ? `${watchStart}–${watchEnd}` : "";

  // getClassesCoursesS ne lève pas d'exception : un échec renvoie { success: false, message } au lieu d'un tableau.
  // La liste sert à repérer une salle déjà occupée : sans elle, on prévient plutôt que de garder un objet
  const getClassesCourses = useCallback(async () => {
    const result = await getClassesCoursesS();
    if (Array.isArray(result)) setClassCourses(result);
    else {
      setClassCourses([]);
      setAlert({ type: "warning", message: result?.message ?? "Impossible de charger les séances existantes." });
    }
  }, []);

  useEffect(() => {
    const getPrograms = async () => {
      try {
        const { list, error } = listOrError(await getProgramsS(), "Impossible de charger les programmes.");
        setPrograms(list);
        if (error) setAlert({ type: "warning", message: error });
      } catch (e) {
        console.error(e);
      }
    };
    const getClassrooms = async () => {
      try {
        const { list, error } = listOrError(await getClassroomsS(), "Impossible de charger les salles.");
        setClassrooms(list);
        if (error) setAlert({ type: "warning", message: error });
      } catch (e) {
        console.error(e);
      }
    };

    // Tout le catalogue d'un coup : la liste des cours suit la session sans attendre un programme,
    // et les filtres (session, programme) se font ensuite en mémoire
    const getCourses = async () => {
      const { list, error } = listOrError(await getCoursesS(), "Impossible de charger les cours.");
      setCourses(list);
      if (error) setAlert({ type: "warning", message: error });
    };

    getPrograms();
    getClassrooms();
    getCourses();
    getClassesCourses();
  }, [getClassesCourses]);

  const showAlert = (type, message) => {
    setAlert({ type, message });
    setTimeout(() => setAlert(null), 5000);
  };

  // Cours proposés à la session choisie (colonnes winter, summer, autumn à 1), puis, si on en choisit un, ceux du
  // programme. L'année ne change pas l'offre de cours. Le programme n'est pas envoyé : ce n'est qu'un filtre.
  const offeredCourses = useMemo(
    () =>
      session
        ? courses.filter((c) => c[SESSION_FLAG[session]] == 1 && (!programSigles || programSigles.has(c.sigle)))
        : [],
    [courses, session, programSigles],
  );

  // Changer de session ne doit pas laisser sélectionné un cours qui n'y est pas offert
  useEffect(() => {
    const selected = getValues("courseSigle");
    if (selected && !offeredCourses.some((c) => c.sigle === selected)) setValue("courseSigle", "");
  }, [offeredCourses, getValues, setValue]);

  const handleProgramChange = async (title) => {
    setProgramTitle(title);
    if (!title) {
      setProgramSigles(null);
      return;
    }
    // L'API attend { programsTitles: [...] } en JSON : une chaîne seule partait en formulaire (415)
    const { list, error } = listOrError(
      await getProgramCoursesS({ programsTitles: [title] }),
      "Impossible de charger les cours du programme.",
    );
    if (error) {
      // Sans la liste du programme, on garde tous les cours de la session plutôt qu'une liste vide
      setProgramSigles(null);
      showAlert("warning", error);
    } else setProgramSigles(new Set(list.map((c) => c.sigle)));
  };

  const handleCreateCourse = async (data) => {
    const payload = {
      classeName: data.classeName,
      sessionCourse: session,
      courseSigle: data.courseSigle,
      jours: data.jours,
      startTime: data.startTime,
      endTime: data.endTime,
      yearCourse: data.yearCourse,
      employeeCode: user?.code,
    };

    // Salle déjà occupée : même salle, même session (nom et année), plages qui se chevauchent le même jour
    const conflict = classCourses.find(
      (c) =>
        c.classeName === payload.classeName &&
        c.sessionCourse === payload.sessionCourse &&
        String(c.yearCourse) === String(payload.yearCourse) &&
        overlaps(c, payload),
    );

    if (conflict) {
      showAlert(
        "error",
        `Cette salle est déjà occupée : ${conflict.courseSigle} le ${conflict.jours} de ${conflict.startTime} à ${conflict.endTime}.`,
      );
      return;
    }

    setIsLoading(true);
    try {
      const result = await createClasseCourseS(payload);
      if (result.success) {
        showAlert(
          "success",
          `Séance créée — ${payload.courseSigle} · ${payload.jours} ${payload.startTime}–${payload.endTime}`,
        );
        setRecentSeances((prev) => [{ ...payload }, ...prev]);
        await getClassesCourses();
        reset({
          yearCourse: data.yearCourse,
          classeName: "",
          courseSigle: "",
          jours: "",
          horaire: "",
          startTime: "",
          endTime: "",
        });
        // On garde année + session + programme pour enchaîner rapidement
        setSession(session);
        setProgramTitle(programTitle);
        setValue("yearCourse", data.yearCourse);
      } else {
        showAlert("error", result.message);
      }
    } catch {
      showAlert("warning", "Impossible de contacter le serveur.");
    } finally {
      setIsLoading(false);
    }
  };

  // Indicateur d'avancement du formulaire
  const steps = [
    { label: "Année", done: !!watchYear },
    { label: "Session", done: !!session },
    { label: "Cours", done: !!watchCourse },
    { label: "Jour", done: !!watchJour },
    { label: "Horaire", done: !!watchHoraire },
  ];
  const progress = steps.filter((s) => s.done).length;

  return (
    <div className="flex h-screen bg-slate-50 overflow-hidden">
      <Sidebar user={user} profilePic={adminPicture} />

      <main className="flex-1 overflow-y-auto">
        {/* Top bar */}
        <div className="h-16 bg-white border-b border-slate-200 flex items-center px-8 sticky top-0 z-10">
          <div>
            <p className="text-sm font-semibold text-slate-900">Planification des séances</p>
            <p className="text-xs text-slate-400">Cours offerts par session</p>
          </div>
        </div>

        <div className="p-8 max-w-5xl grid lg:grid-cols-3 gap-6">
          {/* ── Formulaire (2/3) ── */}
          <div className="lg:col-span-2 flex flex-col gap-5">
            {/* Barre de progression */}
            <div className="bg-white border border-slate-200 rounded-xl p-5">
              <div className="flex items-center justify-between mb-3">
                <p className="text-xs font-semibold text-slate-500 uppercase tracking-wide">Progression</p>
                <p className="text-xs text-slate-400">
                  {progress} / {steps.length} champs
                </p>
              </div>
              <div className="w-full bg-slate-100 rounded-full h-1.5 mb-3">
                <div
                  className="h-1.5 bg-blue-700 rounded-full transition-all"
                  style={{ width: `${(progress / steps.length) * 100}%` }}
                />
              </div>
              <div className="flex flex-wrap gap-2">
                {steps.map((s) => (
                  <span
                    key={s.label}
                    className={`text-xs font-medium px-2 py-0.5 rounded-full border ${
                      s.done ? "bg-blue-50 text-blue-700 border-blue-100" : "bg-white text-slate-400 border-slate-200"
                    }`}
                  >
                    {s.done && "✓ "}
                    {s.label}
                  </span>
                ))}
              </div>
            </div>

            {/* Alertes */}
            {alert && <FloatingAlert type={alert.type} message={alert.message} onClose={() => setAlert(null)} />}

            {/* Formulaire */}
            <form
              onSubmit={handleSubmit(handleCreateCourse)}
              className="bg-white border border-slate-200 rounded-xl p-6 flex flex-col gap-5"
            >
              <p className="text-sm font-semibold text-slate-900 border-b border-slate-100 pb-3">
                Nouvelle séance de cours
              </p>

              {/* Ligne 1 : Année + Session */}
              <div className="grid grid-cols-2 gap-4">
                <Field label="Année académique" error={errors.yearCourse?.message}>
                  <select className={inputCls} {...register("yearCourse", { required: "Requis." })}>
                    <option value="">Sélectionner</option>
                    <option value={currentYear}>{currentYear}</option>
                    <option value={currentYear + 1}>{currentYear + 1}</option>
                  </select>
                </Field>

                <Field label="Session">
                  <select className={inputCls} value={session} onChange={(e) => setSession(e.target.value)}>
                    <option value="">Sélectionner</option>
                    {SESSIONS.map((s) => (
                      <option key={s.key} value={s.key}>
                        {s.key}
                      </option>
                    ))}
                  </select>
                </Field>
              </div>

              {/* Ligne 2 : Programme + Cours */}
              <div className="grid grid-cols-2 gap-4">
                <Field label="Programme">
                  <select
                    className={inputCls}
                    value={programTitle}
                    onChange={(e) => handleProgramChange(e.target.value)}
                  >
                    {/* Facultatif : réduit la liste des cours à ceux d'un programme */}
                    <option value="">Tous les programmes</option>
                    {programs.map((p) => (
                      <option key={p.title} value={p.title}>
                        {p.title} — {p.programName}
                      </option>
                    ))}
                  </select>
                </Field>

                <Field label="Cours" error={errors.courseSigle?.message}>
                  <select
                    className={`${inputCls} ${!session ? "opacity-50 cursor-not-allowed" : ""}`}
                    disabled={!session}
                    {...register("courseSigle", { required: "Requis." })}
                  >
                    <option value="">
                      {!session
                        ? "Choisir d'abord une session"
                        : offeredCourses.length === 0
                          ? programTitle
                            ? "Aucun cours de ce programme à cette session"
                            : "Aucun cours offert à cette session"
                          : "Sélectionner"}
                    </option>
                    {offeredCourses.map((c) => (
                      <option key={c.sigle} value={c.sigle}>
                        {c.sigle} — {c.fullName}
                      </option>
                    ))}
                  </select>
                </Field>
              </div>

              {/* Salle */}
              <Field label="Salle de classe" error={errors.classeName?.message}>
                <select className={inputCls} {...register("classeName", { required: "Requis." })}>
                  <option value="">Sélectionner une salle</option>
                  {classrooms.map((r) => (
                    <option key={r.classeName} value={r.classeName}>
                      {r.classeName} · {r.typeOfClasse} · {r.capacity} places
                    </option>
                  ))}
                </select>
              </Field>

              {/* Ligne 3 : Jour + Plage horaire */}
              <div className="grid grid-cols-2 gap-4">
                <Field label="Jour" error={errors.jours?.message}>
                  <select className={inputCls} {...register("jours", { required: "Requis." })}>
                    <option value="">Sélectionner</option>
                    {JOURS.map((j) => (
                      <option key={j} value={j}>
                        {j}
                      </option>
                    ))}
                  </select>
                </Field>

                <Field label="Heure de début" error={errors.startTime?.message}>
                  <select className={inputCls} {...register("startTime", { required: "Requis." })}>
                    <option value="">Sélectionner</option>
                    {HEURES_DEBUT.map((h) => (
                      <option key={h} value={h}>
                        {h}
                      </option>
                    ))}
                  </select>
                </Field>

                <Field label="Heure de fin" error={errors.endTime?.message}>
                  <select
                    className={inputCls}
                    {...register("endTime", {
                      required: "Requis.",
                      validate: (end) => {
                        const start = getValues("startTime");
                        if (!start) return "Sélectionnez d'abord une heure de début.";
                        const [sh, sm] = start.split(":").map(Number);
                        const [eh, em] = end.split(":").map(Number);
                        const diff = eh * 60 + em - (sh * 60 + sm);
                        if (diff <= 0) return "L'heure de fin doit être après l'heure de début.";
                        if (diff < 90) return "Un cours dure minimum 1 heure 30.";
                        if (diff > 180) return "Un cours dure maximum 3 heures.";
                        return true;
                      },
                    })}
                  >
                    <option value="">Sélectionner</option>
                    {HEURES_FIN.map((h) => (
                      <option key={h} value={h}>
                        {h}
                      </option>
                    ))}
                  </select>
                </Field>
              </div>

              {/* Récapitulatif avant soumission */}
              {watchYear && session && watchCourse && watchJour && watchHoraire && (
                <div className="bg-blue-50 border border-blue-100 rounded-xl p-4 text-sm text-blue-800">
                  <p className="font-semibold mb-1">Récapitulatif</p>
                  <p>
                    {watchCourse} · {session} {watchYear} · {watchJour} · {watchHoraire}
                  </p>
                </div>
              )}

              <button
                type="submit"
                disabled={isLoading}
                className="w-full bg-blue-800 hover:bg-blue-900 disabled:opacity-50 text-white font-medium rounded-lg py-2.5 text-sm transition-colors flex items-center justify-center gap-2"
              >
                {isLoading ? (
                  "Enregistrement..."
                ) : (
                  <>
                    <HiPlus className="w-4 h-4" /> Créer la séance
                  </>
                )}
              </button>
            </form>
          </div>

          {/* ── Colonne droite : séances récentes ── */}
          <div className="flex flex-col gap-4">
            <div className="bg-white border border-slate-200 rounded-xl p-5">
              <p className="text-xs font-semibold text-slate-500 uppercase tracking-wide mb-1">Séances ajoutées</p>
              <p className="text-xs text-slate-400 mb-4">Cette session de travail</p>
              {recentSeances.length === 0 ? (
                <p className="text-sm text-slate-400 text-center py-6">Aucune séance créée pour l&apos;instant.</p>
              ) : (
                <div className="flex flex-col gap-3">
                  {recentSeances.map((s, i) => (
                    <SeanceCard key={i} seance={s} />
                  ))}
                </div>
              )}
            </div>

            <SessionCopyPanel onCopied={getClassesCourses} />

            {/* Rappel des salles disponibles */}
            {classrooms.length > 0 && (
              <div className="bg-white border border-slate-200 rounded-xl p-5">
                <p className="text-xs font-semibold text-slate-500 uppercase tracking-wide mb-3">Salles disponibles</p>
                <div className="flex flex-col gap-2">
                  {classrooms.map((r) => (
                    <div key={r.classeName} className="flex items-center justify-between text-xs">
                      <span className="font-medium text-slate-700">{r.classeName}</span>
                      <span className="text-slate-400">
                        {r.capacity} pl. · {r.typeOfClasse}
                      </span>
                    </div>
                  ))}
                </div>
              </div>
            )}
          </div>
        </div>
      </main>
    </div>
  );
};

export default CourseCreate;
