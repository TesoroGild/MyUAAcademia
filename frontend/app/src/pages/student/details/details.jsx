import { HiCheck, HiExclamation, HiX, HiOutlineEye, HiOutlinePencilAlt } from "react-icons/hi";
import logo from "../../../assets/img/UA_Logo.png";
import userPicture from "../../../assets/img/User_Icon.png";
import Sidebar from "../../sidebar/sidebar";
import { useCallback, useEffect, useState } from "react";
import { useNavigate, useParams, useLocation } from "react-router-dom";
import { Avatar, Toast, ToastToggle } from "flowbite-react";
import { getStudentS } from "../../../services/user.service";
import { getFilesS } from "../../../services/files.service";
import { getStudentProgramsS, reviewApplicationsS } from "../../../services/program.service";
import { update } from "../../../services/profile.service";
import StatusBadge from "../../../components/statusBadge";
import { PROGRAM_STATUS } from "../../../utils/programStatus.util";
import { ADMIN_ROLES } from "../../../utils/roles.util";
import { gradeLabel } from "../../../utils/grades.utill";
import { currentPrograms } from "../../../utils/studentPrograms.util";
import FilePreviewModal from "../../../components/FilePreviewModal";
import { displayPhone } from "../../../utils/phone.util";
import ProfileEditModal from "../../../components/ProfileEditModal";
import { buildProfilePayload } from "../../../utils/profileForm.util";
import { validateBirthDate } from "../../../utils/birthDate.util";
import { LEGAL_STATUS_OPTIONS, SEXE_OPTIONS, legalStatusLabel, sexeLabel } from "../../../utils/identity.util";

// ── Petit composant champ info ───────────────────────────────────────────────
const InfoRow = ({ label, value }) => (
  <div className="flex flex-col gap-0.5">
    <span className="text-xs text-slate-400 uppercase tracking-wide font-medium">{label}</span>
    <span className="text-sm text-slate-800 font-medium">{value || "—"}</span>
  </div>
);

// ── Page principale ──────────────────────────────────────────────────────────
const StudentDetails = ({ user }) => {
  const { permanentcode } = useParams();
  const location = useLocation();
  const navigate = useNavigate();
  const userToDisplay = location.state?.userInProcess;
  const isAdmin = ADMIN_ROLES.includes(user?.userRole?.toLowerCase());
  const isStudent = user?.userRole?.toLowerCase() === "student";
  // Correction de l'état civil : registrariat seulement (le rôle secrétaire n'est pas encore défini côté front)
  const canEditIdentity = ["admin", "director"].includes(user?.userRole?.toLowerCase());
  const targetCode = isStudent ? user.permanentCode : permanentcode;

  const [student, setStudent] = useState({
    firstName: "",
    lastName: "",
    sexe: "",
    userRole: "",
    phoneNumber: "",
    department: "",
    faculty: "",
    lvlDegree: "",
    birthDay: "",
    nas: "",
    permanentCode: "",
    personalEmail: "",
    professionalEmail: "",
    nationality: "",
    streetAddress: "",
  });
  const [files, setFiles] = useState([]);
  const [programs, setPrograms] = useState([]);
  const [decisions, setDecisions] = useState({});
  const [openModal, setOpenModal] = useState(false);
  const [editError, setEditError] = useState(null);
  const [isSaving, setIsSaving] = useState(false);
  const [profileModForm, setProfileModForm] = useState({});
  const [toasts, setToasts] = useState({ error: false, warning: false, success: false, errorMsg: "" });
  const [warnToast, setWarnToast] = useState(false);
  const [previewFile, setPreviewFile] = useState(null);
  // Dossier introuvable ou refusé : on montre le message du back au lieu d'une fiche vide
  const [loadError, setLoadError] = useState(null);

  const showToast = (type, msg = "") => {
    setToasts((t) => ({ ...t, [type]: true, errorMsg: msg }));
    setTimeout(() => setToasts((t) => ({ ...t, [type]: false })), 5000);
  };

  // Programmes refusés ou en panne : message dans la section, au lieu de « Aucun programme en cours »
  const [programsError, setProgramsError] = useState(null);

  // getStudentProgramsS ne lève pas d'exception : un échec renvoie { success: false, message }
  const loadPrograms = useCallback(async () => {
    const result = await getStudentProgramsS(targetCode);
    if (result.success) {
      setPrograms(result.programs);
      setProgramsError(null);
    } else setProgramsError(result.message ?? "Impossible de charger les programmes.");
  }, [targetCode]);

  useEffect(() => {
    const getStudent = async (code) => {
      if (!code) return;

      // getStudentS ne lève pas d'exception : en cas d'échec il renvoie { success: false, message }
      const result = await getStudentS(code);
      if (result?.success === false) setLoadError(result.message ?? "Impossible de charger ce dossier.");
      else setStudent(result);
    };

    const getFiles = async () => {
      const response = await getFilesS(targetCode);
      if (response.success) {
        setFiles(response.files ?? []);
      } else {
        setWarnToast(true);
        setTimeout(() => setWarnToast(false), 5000);
      }
    };

    if (userToDisplay) setStudent(userToDisplay);
    else getStudent(targetCode);
    getFiles();
    loadPrograms();
  }, [loadPrograms, targetCode, userToDisplay]);

  // Sections du formulaire selon qui modifie : l'étudiant gère ses coordonnées et son mot de passe,
  // le registrariat corrige aussi l'état civil (le code permanent ne change jamais)
  const editSections = [
    {
      title: "Coordonnées",
      fields: [
        { id: "phoneNumber", label: "Téléphone", type: "phone" },
        { id: "personalEmail", label: "Courriel personnel", type: "email" },
        { id: "streetAddress", label: "Adresse" },
        { id: "nas", label: "NAS", type: "nas", hint: "9 chiffres" },
      ],
    },
    ...(canEditIdentity
      ? [
          {
            title: "Identité",
            hint: "Correction sur justificatif. Le code permanent ne change pas ; le courriel scolaire suit le nom.",
            fields: [
              { id: "lastName", label: "Nom", required: true },
              { id: "firstName", label: "Prénom", required: true },
              { id: "birthDay", label: "Date de naissance", type: "date", required: true },
              { id: "sexe", label: "Sexe", type: "select", options: SEXE_OPTIONS, required: true },
              { id: "nationality", label: "Nationalité", required: true },
              { id: "legalStatus", label: "Statut légal", type: "select", options: LEGAL_STATUS_OPTIONS },
            ],
          },
        ]
      : []),
    ...(isStudent
      ? [
          {
            title: "Mot de passe",
            fields: [
              {
                id: "pwd",
                label: "Nouveau mot de passe",
                type: "password",
                hint: "Laisser vide pour ne pas le modifier",
              },
            ],
          },
        ]
      : []),
  ];

  const initUpdForm = () => {
    setProfileModForm({
      phoneNumber: student.phoneNumber || "",
      personalEmail: student.personalEmail || "",
      streetAddress: student.streetAddress || "",
      nas: student.nas ? String(student.nas) : "",
      lastName: student.lastName || "",
      firstName: student.firstName || "",
      birthDay: student.birthDay || "",
      sexe: student.sexe || "",
      nationality: student.nationality || "",
      legalStatus: student.legalStatus || "",
      pwd: "",
    });
    setEditError(null);
    setOpenModal(true);
  };

  const handleModifyChange = (name, value) => setProfileModForm((f) => ({ ...f, [name]: value }));

  const updateProfile = async (e) => {
    e.preventDefault();
    if (canEditIdentity) {
      const birthError = validateBirthDate(profileModForm.birthDay, "student");
      if (birthError !== true) return setEditError(birthError);
    }
    setIsSaving(true);
    // update ne lève pas d'exception : un échec renvoie { success: false, code, message }
    const res = await update({ permanentCode: targetCode, ...buildProfilePayload(editSections, profileModForm) });
    setIsSaving(false);
    if (res.success) {
      setOpenModal(false);
      setStudent((s) => ({ ...s, ...res.student }));
    } else {
      setEditError(res.message);
    }
  };

  if (!targetCode) {
    return (
      <div className="flex h-screen bg-slate-50">
        <Sidebar user={user} profilePic={userPicture} />
        <main className="flex-1 flex items-center justify-center text-slate-400 text-sm">Aucun étudiant trouvé.</main>
      </div>
    );
  }

  if (loadError) {
    return (
      <div className="flex h-screen bg-slate-50">
        <Sidebar user={user} profilePic={userPicture} />
        <main className="flex-1 flex items-center justify-center p-8">
          <p role="alert" className="text-sm text-slate-500">
            {loadError}
          </p>
        </main>
      </div>
    );
  }

  const pending = programs.filter((p) => p.status === PROGRAM_STATUS.Pending);
  const enrolled = currentPrograms(programs);

  const decide = (title, status) => setDecisions((d) => ({ ...d, [title]: status })); // plus de mutation de l'objet

  const acceptAll = () => setDecisions(Object.fromEntries(pending.map((p) => [p.title, PROGRAM_STATUS.Accepted])));

  const submitDecisions = async () => {
    const payload = Object.entries(decisions).map(([title, status]) => ({ title, status }));
    if (payload.length === 0) return;
    try {
      const result = await reviewApplicationsS({ permanentCode: targetCode, decisions: payload });
      if (result.success) {
        showToast("success");
        setDecisions({});
        loadPrograms();
      } else {
        showToast("error", result.message);
      }
    } catch {
      showToast("warning");
    }
  };

  return (
    <div className="flex h-screen bg-slate-50 overflow-hidden">
      <Sidebar user={user} profilePic={userPicture} />

      <main className="flex-1 overflow-y-auto">
        {/* Top bar */}
        <div className="h-16 bg-white border-b border-slate-200 flex items-center justify-between px-8 sticky top-0 z-10">
          <div>
            <p className="text-sm font-semibold text-slate-900">
              {student.firstName} {student.lastName}
            </p>
            <p className="text-xs text-slate-400">{targetCode}</p>
          </div>
          <button
            onClick={initUpdForm}
            className="flex items-center gap-2 border border-slate-200 hover:border-blue-700 hover:text-blue-800 text-slate-600 text-xs font-medium px-3 py-2 rounded-lg transition-colors"
          >
            <HiOutlinePencilAlt className="w-4 h-4" />
            Modifier le profil
          </button>
        </div>

        <div className="p-8 flex flex-col gap-6 max-w-5xl">
          {/* Toasts */}
          <div className="fixed top-4 right-4 z-50 flex flex-col gap-2">
            {warnToast && (
              <Toast>
                <div className="inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-orange-100 text-orange-500">
                  <HiExclamation className="h-5 w-5" />
                </div>
                <div className="ml-3 text-sm font-normal">Impossible de contacter le serveur. Veuillez réessayer.</div>
                <ToastToggle />
              </Toast>
            )}
            {/*errorToast.show && (
                <Toast>
                  <div className="inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-red-100 text-red-500">
                      <HiX className="h-5 w-5" />
                  </div>
                  <div className="ml-3 text-sm font-normal">{errorToast.message}</div>
                  <ToastToggle />
                </Toast>
              )*/}
          </div>

          {/* ── CARTE RECTO — Identité ── */}
          <section>
            <h2 className="text-xs font-semibold text-slate-400 uppercase tracking-widest mb-3">
              Carte étudiante — Recto
            </h2>
            <div className="bg-white border border-slate-200 rounded-2xl overflow-hidden">
              {/* Bandeau bleu */}
              <div className="bg-blue-800 h-2 w-full" />
              <div className="p-6 flex gap-6 items-start">
                {/* Photo */}
                <div className="shrink-0 flex flex-col items-center gap-2">
                  <Avatar img={userPicture} bordered size="xl" rounded />
                  <span className="text-xs text-slate-400">Étudiant</span>
                </div>
                {/* Infos identité */}
                <div className="flex-1 grid grid-cols-2 md:grid-cols-3 gap-x-8 gap-y-4">
                  <InfoRow label="Nom" value={student.lastName} />
                  <InfoRow label="Prénom" value={student.firstName} />
                  <InfoRow label="Code permanent" value={targetCode} />
                  <InfoRow label="Date de naissance" value={student.birthDay} />
                  <InfoRow label="Sexe" value={sexeLabel(student.sexe)} />
                  <InfoRow label="Nationalité" value={student.nationality} />
                  <InfoRow label="Statut légal" value={legalStatusLabel(student.legalStatus)} />
                  <InfoRow label="Adresse" value={student.streetAddress} />
                  <InfoRow label="Téléphone" value={displayPhone(student.phoneNumber)} />
                  <InfoRow label="NAS" value={student.nas} />
                </div>
                {/* Logo établissement */}
                <div className="shrink-0 hidden md:flex flex-col items-center gap-1 opacity-70">
                  <img src={logo} alt="UA" className="w-12 h-12 object-contain" />
                  <span className="text-xs font-bold text-blue-800 tracking-wide">MyUA</span>
                </div>
              </div>
              <div className="border-t border-slate-100 px-6 py-3 bg-slate-50 flex gap-1 items-center">
                <div className="w-2 h-2 rounded-full bg-blue-800" />
                <span className="text-xs text-slate-400 tracking-wide">
                  Academia — Carte officielle d&apos;étudiant
                </span>
              </div>
            </div>
          </section>

          {/* ── CARTE VERSO — Informations académiques ── */}
          <section>
            <h2 className="text-xs font-semibold text-slate-400 uppercase tracking-widest mb-3">
              Carte étudiante — Verso
            </h2>
            <div className="bg-white border border-slate-200 rounded-2xl overflow-hidden">
              <div className="bg-slate-700 h-2 w-full" />
              <div className="p-6 grid grid-cols-2 md:grid-cols-3 gap-x-8 gap-y-4">
                <InfoRow label="Email personnel" value={student.personalEmail} />
                <InfoRow label="Email scolaire" value={student.professionalEmail} />
              </div>
              {/* Un étudiant peut suivre plusieurs programmes : une ligne par programme en cours */}
              <div className="px-6 pb-6">
                <span className="text-xs text-slate-400 uppercase tracking-wide font-medium">
                  Programme(s) en cours
                </span>
                {programsError ? (
                  <p role="alert" className="text-sm text-red-700 mt-1">
                    {programsError}
                  </p>
                ) : enrolled.length === 0 ? (
                  <p className="text-sm text-slate-500 mt-1">Aucun programme en cours</p>
                ) : (
                  <ul className="mt-2 flex flex-col gap-2">
                    {enrolled.map((p) => (
                      <li
                        key={p.title}
                        className="grid grid-cols-2 md:grid-cols-4 gap-x-8 gap-y-1 border border-slate-100 rounded-lg px-4 py-2.5"
                      >
                        <InfoRow label="Programme" value={p.programName ? `${p.title} · ${p.programName}` : p.title} />
                        <InfoRow label="Niveau" value={gradeLabel(p.grade)} />
                        <InfoRow label="Faculté" value={p.faculty} />
                        <InfoRow label="Département" value={p.department} />
                      </li>
                    ))}
                  </ul>
                )}
              </div>
              <div className="border-t border-slate-100 px-6 py-3 bg-slate-50 flex justify-between items-center">
                <span className="text-xs text-slate-400">Session en cours</span>
                <button
                  onClick={() => navigate("/bulletin", { state: { studentToShow: targetCode } })}
                  className="text-xs font-medium text-blue-700 hover:underline"
                >
                  Voir le bulletin →
                </button>
              </div>
            </div>
          </section>

          {(isAdmin || isStudent) && files.length > 0 && (
            <section>
              <h2 className="text-xs font-semibold text-slate-400 uppercase tracking-widest mb-3">Documents joints</h2>
              <div className="bg-white border border-slate-200 rounded-xl p-6 flex flex-col gap-2">
                {files.map((file) => (
                  <button
                    key={file.fileName}
                    onClick={() => setPreviewFile(file.fileName)}
                    className="flex items-center gap-2 text-sm text-blue-700 hover:text-blue-900 hover:underline transition-colors text-left"
                  >
                    <HiOutlineEye className="w-4 h-4 shrink-0" />
                    {file.fileName}
                  </button>
                ))}
              </div>
            </section>
          )}

          {programs.length > 0 && (
            <section>
              <h2 className="text-xs font-semibold text-slate-400 uppercase tracking-widest mb-3">Candidatures</h2>
              <div className="bg-white border border-slate-200 rounded-xl p-6 flex flex-col gap-4">
                <div className="grid sm:grid-cols-2 lg:grid-cols-3 gap-4">
                  {programs.map((p) => {
                    const isPending = p.status === PROGRAM_STATUS.Pending;
                    const choice = decisions[p.title];
                    return (
                      <div
                        key={p.title}
                        className={`border rounded-xl p-4 transition-colors ${
                          choice === PROGRAM_STATUS.Accepted
                            ? "border-blue-300 bg-blue-50"
                            : choice === PROGRAM_STATUS.Refused
                              ? "border-red-300 bg-red-50"
                              : "border-slate-200 bg-slate-50"
                        }`}
                      >
                        <div className="flex items-start justify-between gap-2 mb-1">
                          <p className="text-sm font-semibold text-slate-900">{p.title}</p>
                          <StatusBadge status={choice ?? p.status} />
                        </div>
                        <p className="text-xs text-slate-500 mb-1">{p.programName}</p>
                        <div className="grid grid-cols-2 gap-2 mb-3">
                          <InfoRow label="Niveau" value={gradeLabel(p.grade)} />
                          <InfoRow label="Faculté" value={p.faculty} />
                          <InfoRow label="Département" value={p.department} />
                        </div>

                        {p.status === PROGRAM_STATUS.Refused && p.refusalReason && (
                          <p className="text-xs text-red-600 mb-2">Motif : {p.refusalReason}</p>
                        )}

                        {/* Boutons de décision : admin uniquement, candidature en attente uniquement */}
                        {isAdmin && isPending && (
                          <div className="flex gap-2">
                            <button
                              onClick={() => decide(p.title, PROGRAM_STATUS.Refused)}
                              className={`flex-1 flex items-center justify-center gap-1 py-2 rounded-lg text-xs font-medium border transition-colors ${
                                choice === PROGRAM_STATUS.Refused
                                  ? "bg-red-500 text-white border-red-500"
                                  : "bg-white text-slate-500 border-slate-200 hover:border-red-300"
                              }`}
                            >
                              <HiX className="w-4 h-4" /> Refuser
                            </button>
                            <button
                              onClick={() => decide(p.title, PROGRAM_STATUS.Accepted)}
                              className={`flex-1 flex items-center justify-center gap-1 py-2 rounded-lg text-xs font-medium border transition-colors ${
                                choice === PROGRAM_STATUS.Accepted
                                  ? "bg-blue-600 text-white border-blue-600"
                                  : "bg-white text-slate-500 border-slate-200 hover:border-blue-300"
                              }`}
                            >
                              <HiCheck className="w-4 h-4" /> Accepter
                            </button>
                          </div>
                        )}
                      </div>
                    );
                  })}
                </div>

                {/* Documents */}
                {isAdmin && files.length > 0 && (
                  <div className="border border-slate-200 rounded-xl p-4">
                    <p className="text-xs font-semibold text-slate-500 uppercase tracking-wide mb-3">
                      Documents joints
                    </p>
                    <div className="flex flex-col gap-2">
                      {files.map((file) => (
                        <button
                          key={file.fileName}
                          onClick={() => setPreviewFile(file.fileName)}
                          className="flex items-center gap-2 text-sm text-blue-700 hover:text-blue-900 hover:underline transition-colors"
                        >
                          <HiOutlineEye className="w-4 h-4 shrink-0" />
                          {file.fileName}
                        </button>
                      ))}
                    </div>
                  </div>
                )}

                {/* Actions admin */}
                {isAdmin && pending.length > 0 && (
                  <div className="flex items-center gap-3 pt-2">
                    <button
                      onClick={submitDecisions}
                      disabled={Object.keys(decisions).length === 0}
                      className="bg-blue-800 hover:bg-blue-900 disabled:opacity-40 disabled:cursor-not-allowed text-white text-sm font-medium px-5 py-2.5 rounded-lg transition-colors"
                    >
                      Confirmer les décisions
                    </button>
                    {pending.length > 1 && (
                      <button
                        onClick={acceptAll}
                        className="text-sm font-medium text-blue-700 border border-blue-200 hover:border-blue-400 px-4 py-2.5 rounded-lg transition-colors"
                      >
                        Tout accepter
                      </button>
                    )}
                    {toasts.success && <span className="text-xs text-green-700">Décisions enregistrées.</span>}
                    {toasts.warning && (
                      <span className="text-xs text-orange-600">Impossible de contacter le serveur.</span>
                    )}
                    {toasts.error && <span className="text-xs text-red-600">{toasts.errorMsg}</span>}
                  </div>
                )}
              </div>
            </section>
          )}
        </div>
      </main>

      {previewFile && (
        <FilePreviewModal permanentCode={targetCode} fileName={previewFile} onClose={() => setPreviewFile(null)} />
      )}

      {/* ── Modal modification ── */}
      <ProfileEditModal
        open={openModal}
        onClose={() => setOpenModal(false)}
        sections={editSections}
        form={profileModForm}
        onChange={handleModifyChange}
        onSubmit={updateProfile}
        error={editError}
        isSaving={isSaving}
        ageKind="student"
      />
    </div>
  );
};

export default StudentDetails;
