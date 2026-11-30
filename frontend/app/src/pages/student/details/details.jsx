import {
  HiCheck, HiExclamation, HiX, HiOutlineEye, HiOutlinePencilAlt, HiOutlineQuestionMarkCircle,
} from "react-icons/hi";
import logo from "../../../assets/img/UA_Logo.png";
import userPicture from "../../../assets/img/User_Icon.png";
import Sidebar from "../../sidebar/sidebar";
import { useCallback, useEffect, useState } from "react";
import { useNavigate, useParams, useLocation } from "react-router-dom";
import { Avatar, Tooltip, Toast, ToastToggle } from "flowbite-react";
import { getStudentS } from "../../../services/user.service";
import { getFilesS } from "../../../services/files.service";
import { getStudentProgramsS, reviewApplicationsS } from "../../../services/program.service";
import { update } from "../../../services/profile.service";
import StatusBadge from "../../../components/statusBadge";
import { PROGRAM_STATUS } from "../../../utils/programStatus.util";
import { ADMIN_ROLES } from "../../../utils/roles.util";
import { gradeLabel } from "../../../utils/grades.utill";
import FilePreviewModal from "../../../components/FilePreviewModal";
import PhoneInput from "react-phone-number-input";
import "react-phone-number-input/style.css";
import { displayPhone, toE164 } from "../../../utils/phone.util";

// ── Petit composant champ info ───────────────────────────────────────────────
const InfoRow = ({ label, value }) => (
  <div className="flex flex-col gap-0.5">
    <span className="text-xs text-slate-400 uppercase tracking-wide font-medium">{label}</span>
    <span className="text-sm text-slate-800 font-medium">{value || "—"}</span>
  </div>
);

// ── Modal modification ───────────────────────────────────────────────────────
const EditModal = ({ open, onClose, form, onChange, onSubmit, showAlert, fields }) => {
  if (!open) return null;
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 backdrop-blur-sm" onClick={onClose}>
      <div className="bg-white rounded-2xl shadow-xl p-8 w-full max-w-md mx-4" onClick={(e) => e.stopPropagation()}>
        <h2 className="text-lg font-semibold text-slate-900 mb-6">Modifier le profil</h2>
        <form onSubmit={onSubmit} className="flex flex-col gap-4">
          {fields.map(({ id, label, type = "text", optional }) => (
            <div key={id} className="flex flex-col gap-1.5">
              <div className="flex items-center gap-1.5">
                <label htmlFor={id} className="text-sm font-medium text-slate-700">{label}</label>
                {optional && (
                  <Tooltip content="Laisser vide pour ne pas modifier">
                    <HiOutlineQuestionMarkCircle className="w-4 h-4 text-slate-400" />
                  </Tooltip>
                )}
              </div>
              {type === "phone" ? (
                <PhoneInput id={id} defaultCountry="CA" value={form[id] || undefined}
                  onChange={(v) => onChange({ target: { name: id, value: v ?? "" } })}
                  numberInputProps={{ className: "border border-slate-300 rounded-lg px-3 py-2.5 text-sm w-full focus:outline-none focus:ring-2 focus:ring-blue-700" }} />
              ) : (
                <input
                  type={type}
                  id={id}
                  name={id}
                  value={form[id] ?? ""}
                  onChange={onChange}
                  required={!optional}
                  className="border border-slate-300 rounded-lg px-3 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-blue-700 focus:border-transparent transition"
                />
              )}
            </div>
          ))}
          {showAlert && (
            <p className="text-xs text-red-600 bg-red-50 border border-red-100 rounded-lg px-3 py-2">
              Une erreur serveur est survenue.
            </p>
          )}
          <button type="submit" className="mt-2 w-full bg-blue-800 hover:bg-blue-900 text-white font-medium rounded-lg py-2.5 text-sm transition-colors">
            Enregistrer les modifications
          </button>
        </form>
        <button onClick={onClose} className="mt-4 w-full text-center text-xs text-slate-400 hover:text-slate-600 transition-colors">
          Annuler
        </button>
      </div>
    </div>
  );
};

// ── Page principale ──────────────────────────────────────────────────────────
const StudentDetails = ({ user }) => {
  const { permanentcode } = useParams();
  const location = useLocation();
  const navigate = useNavigate();
  const userToDisplay = location.state?.userInProcess;
  const isAdmin = ADMIN_ROLES.includes(user?.userRole?.toLowerCase());
  const isStudent  = user?.userRole?.toLowerCase() === "student";
  const targetCode = isStudent ? user.permanentCode : permanentcode;

  const [student, setStudent] = useState({
    firstName: "", lastName: "", sexe: "", userRole: "",
    phoneNumber: "", department: "", faculty: "", lvlDegree: "",
    birthDay: "", nas: "", permanentCode: "", personalEmail: "",
    professionalEmail: "", nationality: "", streetAddress: "",
  });
  const [files, setFiles] = useState([]);
  const [programs, setPrograms] = useState([]);
  const [decisions, setDecisions] = useState({});
  const [openModal, setOpenModal] = useState(false);
  const [showAlert, setShowAlert] = useState(false);
  const [profileModForm, setProfileModForm] = useState({ permanentCode: "", phoneNumber: "", nas: "", pwd: "" });
  const [toasts, setToasts] = useState({ error: false, warning: false, success: false, errorMsg: "" });
  const [warnToast, setWarnToast] = useState(false);
  const [previewFile, setPreviewFile] = useState(null);

  const showToast = (type, msg = "") => {
    setToasts((t) => ({ ...t, [type]: true, errorMsg: msg }));
    setTimeout(() => setToasts((t) => ({ ...t, [type]: false })), 5000);
  };

  const loadPrograms = useCallback(async () => {
    try {
      const result = await getStudentProgramsS(targetCode);
      if (result.success) setPrograms(result.programs);
    } catch (e) { console.error(e); }
  }, [targetCode]);

  useEffect(() => {
    const getStudent = async (code) => {
      if (!code) return;
      
      // getStudentS ne lève pas d'exception : en cas d'échec il renvoie { success: false, message }
      const result = await getStudentS(code);
      if (result?.success === false) console.error(result.message);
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

  const initUpdForm = () => {
    setProfileModForm({ permanentCode: targetCode, phoneNumber: student.phoneNumber || "", nas: student.nas || "", pwd: "" });
    setOpenModal(true);
  };

  const handleModifyChange = (e) => setProfileModForm((f) => ({ ...f, [e.target.name]: e.target.value }));

  const updateProfile = async (e) => {
    e.preventDefault();
    try {
      const modified = await update({ permanentCode: targetCode, phoneNumber: profileModForm.phoneNumber, nas: profileModForm.nas, pwd: profileModForm.pwd });
      // update ne lève pas d'exception : un échec renvoie { success: false, message }
      if (modified && modified.success !== false) { setOpenModal(false); setStudent((s) => ({ ...s, ...modified })); }
      else setShowAlert(true);
    } catch (e) { console.error(e); }
  };

  if (!targetCode) {
    return (
      <div className="flex h-screen bg-slate-50">
        <Sidebar user={user} profilePic={userPicture} />
        <main className="flex-1 flex items-center justify-center text-slate-400 text-sm">Aucun étudiant trouvé.</main>
      </div>
    );
  }

  const pending = programs.filter((p) => p.status === PROGRAM_STATUS.Pending);

  const decide = (title, status) =>
    setDecisions((d) => ({ ...d, [title]: status }));   // plus de mutation de l'objet

  const acceptAll = () =>
    setDecisions(Object.fromEntries(pending.map((p) => [p.title, PROGRAM_STATUS.Accepted])));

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
    } catch { showToast("warning"); }
  };

  return (
    <div className="flex h-screen bg-slate-50 overflow-hidden">
      <Sidebar user={user} profilePic={userPicture} />

      <main className="flex-1 overflow-y-auto">
        {/* Top bar */}
        <div className="h-16 bg-white border-b border-slate-200 flex items-center justify-between px-8 sticky top-0 z-10">
          <div>
            <p className="text-sm font-semibold text-slate-900">{student.firstName} {student.lastName}</p>
            <p className="text-xs text-slate-400">{targetCode}</p>
          </div>
          <button onClick={initUpdForm} className="flex items-center gap-2 border border-slate-200 hover:border-blue-700 hover:text-blue-800 text-slate-600 text-xs font-medium px-3 py-2 rounded-lg transition-colors">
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
                      <div className="ml-3 text-sm font-normal">
                        Impossible de contacter le serveur. Veuillez réessayer.
                    </div>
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
            <h2 className="text-xs font-semibold text-slate-400 uppercase tracking-widest mb-3">Carte étudiante — Recto</h2>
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
                  <InfoRow label="Sexe" value={student.sexe} />
                  <InfoRow label="Nationalité" value={student.nationality} />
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
                <span className="text-xs text-slate-400 tracking-wide">Academia — Carte officielle d&apos;étudiant</span>
              </div>
            </div>
          </section>

          {/* ── CARTE VERSO — Informations académiques ── */}
          <section>
            <h2 className="text-xs font-semibold text-slate-400 uppercase tracking-widest mb-3">Carte étudiante — Verso</h2>
            <div className="bg-white border border-slate-200 rounded-2xl overflow-hidden">
              <div className="bg-slate-700 h-2 w-full" />
              <div className="p-6 grid grid-cols-2 md:grid-cols-3 gap-x-8 gap-y-4">
                <InfoRow label="Rôle" value={student.userRole} />
                <InfoRow label="Email personnel" value={student.personalEmail} />
                <InfoRow label="Email scolaire" value={student.professionalEmail} />
                <InfoRow label="Faculté" value={student.faculty} />
                <InfoRow label="Département" value={student.department} />
                <InfoRow label="Niveau" value={student.lvlDegree} />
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
                  <button key={file.fileName} onClick={() => setPreviewFile(file.fileName)}
                    className="flex items-center gap-2 text-sm text-blue-700 hover:text-blue-900 hover:underline transition-colors text-left">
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
                    const choice    = decisions[p.title];
                    return (
                      <div key={p.title} className={`border rounded-xl p-4 transition-colors ${
                        choice === PROGRAM_STATUS.Accepted ? "border-blue-300 bg-blue-50" :
                        choice === PROGRAM_STATUS.Refused  ? "border-red-300 bg-red-50" :
                        "border-slate-200 bg-slate-50"
                      }`}>
                        <div className="flex items-start justify-between gap-2 mb-1">
                          <p className="text-sm font-semibold text-slate-900">{p.title}</p>
                          <StatusBadge status={choice ?? p.status} />
                        </div>
                        <p className="text-xs text-slate-500 mb-1">{p.programName}</p>
                        <div className="grid grid-cols-2 gap-2 mb-3">
                          <InfoRow label="Niveau"  value={gradeLabel(p.grade)} />
                          <InfoRow label="Faculté" value={p.faculty} />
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
                                choice === PROGRAM_STATUS.Refused ? "bg-red-500 text-white border-red-500" : "bg-white text-slate-500 border-slate-200 hover:border-red-300"
                              }`}
                            >
                              <HiX className="w-4 h-4" /> Refuser
                            </button>
                            <button
                              onClick={() => decide(p.title, PROGRAM_STATUS.Accepted)}
                              className={`flex-1 flex items-center justify-center gap-1 py-2 rounded-lg text-xs font-medium border transition-colors ${
                                choice === PROGRAM_STATUS.Accepted ? "bg-blue-600 text-white border-blue-600" : "bg-white text-slate-500 border-slate-200 hover:border-blue-300"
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
                    <p className="text-xs font-semibold text-slate-500 uppercase tracking-wide mb-3">Documents joints</p>
                    <div className="flex flex-col gap-2">
                      {files.map((file) => (
                        <button key={file.fileName} onClick={() => setPreviewFile(file.fileName)}
                          className="flex items-center gap-2 text-sm text-blue-700 hover:text-blue-900 hover:underline transition-colors">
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
                      <button onClick={acceptAll}
                        className="text-sm font-medium text-blue-700 border border-blue-200 hover:border-blue-400 px-4 py-2.5 rounded-lg transition-colors">
                        Tout accepter
                      </button>
                    )}
                    {toasts.success && <span className="text-xs text-green-700">Décisions enregistrées.</span>}
                    {toasts.warning && <span className="text-xs text-orange-600">Impossible de contacter le serveur.</span>}
                    {toasts.error   && <span className="text-xs text-red-600">{toasts.errorMsg}</span>}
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
      <EditModal
        open={openModal}
        onClose={() => setOpenModal(false)}
        form={profileModForm}
        onChange={handleModifyChange}
        onSubmit={updateProfile}
        showAlert={showAlert}
        fields={[
          { id: "phoneNumber", label: "Téléphone", type: "phone" },
          { id: "nas",         label: "NAS" },
          { id: "pwd",         label: "Nouveau mot de passe", type: "password", optional: true },
        ]}
      />
    </div>
  );
};

export default StudentDetails;