import { HiOutlinePencilAlt, HiOutlineKey } from "react-icons/hi";

import logo from "../../../assets/img/UA_Logo.png";
import adminPicture from "../../../assets/img/Admin.jpg";
import professorPicture from "../../../assets/img/Professor.jpg";

import Sidebar from "../../sidebar/sidebar";

import { getEmployeeS, getAssignmentsS } from "../../../services/employee.service";
import { updateUser } from "../../../services/profile.service";

import { useEffect, useState } from "react";
import { Link, useParams, Navigate } from "react-router-dom";
import { Avatar } from "flowbite-react";
import { toE164, displayPhone } from "../../../utils/phone.util";
import ProfileEditModal from "../../../components/ProfileEditModal";
import { buildProfilePayload } from "../../../utils/profileForm.util";
import { validateBirthDate } from "../../../utils/birthDate.util";
import { LEGAL_STATUS_OPTIONS, SEXE_OPTIONS, legalStatusLabel, sexeLabel } from "../../../utils/identity.util";
import { grantedRoleLabel } from "../../../utils/roles.util";
import { assignmentStatus, periodLabel, assignContractPath } from "../../../utils/assignment.util";
import { contractBadgeOf, formatStartDate, statusOf } from "../../../utils/employee.util";

// Le NAS n'est jamais renvoyé par le back (donnée sensible) : vide dans le formulaire = inchangé
const NAS_HINT = "Jamais affiché. Laisser vide pour ne pas le modifier";
const isIsoDate = (v) => /^\d{4}-\d{2}-\d{2}$/.test(v ?? "");

// Fiche employé modifiée par l'admin (RH) : identité et coordonnées ; le poste relève du contrat
const EDIT_SECTIONS = [
  {
    title: "Identité",
    hint: "Correction sur justificatif. Le code employé ne change pas ; le courriel professionnel suit le nom.",
    fields: [
      { id: "lastName", label: "Nom", required: true },
      { id: "firstName", label: "Prénom", required: true },
      { id: "birthDay", label: "Date de naissance", type: "date" },
      { id: "sexe", label: "Sexe", type: "select", options: SEXE_OPTIONS },
      { id: "nationality", label: "Nationalité" },
      { id: "legalStatus", label: "Statut légal", type: "select", options: LEGAL_STATUS_OPTIONS },
    ],
  },
  {
    title: "Coordonnées",
    fields: [
      { id: "phoneNumber", label: "Téléphone", type: "phone" },
      { id: "personalEmail", label: "Courriel personnel", type: "email" },
      { id: "streetAddress", label: "Adresse" },
      { id: "nas", label: "NAS", type: "nas", hint: NAS_HINT },
    ],
  },
];

const pictureFor = (role) => (role?.toLowerCase() === "professor" ? professorPicture : adminPicture);

// ── Petit composant champ info ───────────────────────────────────────────────
const InfoRow = ({ label, value }) => (
  <div className="flex flex-col gap-0.5">
    <span className="text-xs text-slate-400 uppercase tracking-wide font-medium">{label}</span>
    <span className="text-sm text-slate-800 font-medium">{value || "—"}</span>
  </div>
);

// ── Badge rôle ───────────────────────────────────────────────────────────────
const RoleBadge = ({ role }) => {
  const styles = {
    admin: "bg-purple-50 text-purple-700 border-purple-100",
    professor: "bg-blue-50 text-blue-700 border-blue-100",
    employee: "bg-slate-100 text-slate-600 border-slate-200",
  };
  const style = styles[role?.toLowerCase()] ?? styles.employee;
  const labels = { admin: "Administrateur", professor: "Professeur", employee: "Employé" };
  return (
    <span className={`text-xs font-semibold border px-2 py-0.5 rounded-full ${style}`}>
      {labels[role?.toLowerCase()] ?? role}
    </span>
  );
};

// ── Page principale ──────────────────────────────────────────────────────────
const EmployeeDetails = ({ user }) => {
  const { usercode } = useParams(); // même nom que dans la route
  const [profile, setProfile] = useState({
    firstName: "",
    lastName: "",
    code: "",
    userCode: "",
    department: "",
    faculty: "",
    job: "",
    sexe: "",
    professionalEmail: "",
    personalEmail: "",
    userRole: "",
    phoneNumber: "",
    nas: "",
    birthDay: "",
    nationality: "",
    empStatus: "",
    DateOfTakingOffice: "",
    contracts: "",
  });
  const [openModal, setOpenModal] = useState(false);
  const [editError, setEditError] = useState(null);
  const [isSaving, setIsSaving] = useState(false);
  const [profileModForm, setProfileModForm] = useState({});
  const viewerRole = user?.userRole?.toLowerCase();
  const canSeeAll = viewerRole === "admin" || viewerRole === "director";
  const targetCode = usercode ?? user?.code;
  const isOwnProfile = targetCode === user?.code;
  const canView = isOwnProfile || canSeeAll;
  // Un employé ne modifie pas sa fiche : il passe par les RH, ici l'admin (le back refuse les autres rôles)
  const canEdit = viewerRole === "admin";
  const [assignments, setAssignments] = useState(null);
  // Fiche introuvable ou refusée : on montre le message du back au lieu d'une fiche vide
  const [loadError, setLoadError] = useState(null);
  const isAdminTarget = profile?.userRole?.toLowerCase() === "admin";

  useEffect(() => {
    if (!canView || !targetCode) return;
    // getEmployeeS ne lève pas d'exception : un échec renvoie { success: false, status, code, message }
    const load = async () => {
      const result = await getEmployeeS(targetCode);
      if (result?.success === false) setLoadError(result.message ?? "Impossible de charger cette fiche.");
      else setProfile(result);
    };
    load();
  }, [targetCode, canView]);

  // Historique des contrats : réservé au personnel (admin, direction)
  useEffect(() => {
    if (!canSeeAll || !targetCode) return;
    getAssignmentsS(targetCode).then((res) => setAssignments(res.success ? res.assignments : []));
  }, [targetCode, canSeeAll]);

  const initUpdForm = () => {
    setProfileModForm({
      lastName: profile.lastName || "",
      firstName: profile.firstName || "",
      birthDay: isIsoDate(profile.birthDay) ? profile.birthDay : "",
      sexe: profile.sexe || "",
      nationality: profile.nationality || "",
      legalStatus: profile.userStatus || "",
      phoneNumber: toE164(profile.phoneNumber) ?? "",
      personalEmail: profile.personalEmail || "",
      streetAddress: profile.streetAddress || "",
      nas: profile.nas ? String(profile.nas) : "",
    });
    setEditError(null);
    setOpenModal(true);
  };

  const handleModifyChange = (name, value) => setProfileModForm((f) => ({ ...f, [name]: value }));

  const updateProfile = async (e) => {
    e.preventDefault();
    const birthError = validateBirthDate(profileModForm.birthDay, "employee");
    if (birthError !== true) return setEditError(birthError);
    setIsSaving(true);
    // updateUser ne lève pas d'exception : un échec renvoie { success: false, code, message }
    const res = await updateUser({
      code: profile.code || profile.userCode,
      ...buildProfilePayload(EDIT_SECTIONS, profileModForm),
    });
    setIsSaving(false);
    if (res.success) {
      setOpenModal(false);
      setProfile((p) => ({ ...p, ...res.employee }));
    } else {
      setEditError(res.message);
    }
  };

  if (!user) return null;
  if (!canView) return <Navigate to="/forbidden" replace />;

  if (loadError) {
    return (
      <div className="flex h-screen bg-slate-50">
        <Sidebar user={user} profilePic={pictureFor(user?.userRole)} />
        <main className="flex-1 flex items-center justify-center p-8">
          <p role="alert" className="text-sm text-slate-500">
            {loadError}
          </p>
        </main>
      </div>
    );
  }

  return (
    <div className="flex h-screen bg-slate-50 overflow-hidden">
      <Sidebar user={user} profilePic={pictureFor(user?.userRole)} />

      <main className="flex-1 overflow-y-auto">
        {/* Top bar */}
        <div className="h-16 bg-white border-b border-slate-200 flex items-center justify-between px-8 sticky top-0 z-10">
          <div className="flex items-center gap-3">
            <div>
              <p className="text-sm font-semibold text-slate-900">
                {profile.firstName} {profile.lastName}
              </p>
              <p className="text-xs text-slate-400">{profile.code || profile.userCode}</p>
            </div>
            <RoleBadge role={profile.userRole} />
          </div>
          {canEdit ? (
            <button
              onClick={initUpdForm}
              className="flex items-center gap-2 border border-slate-200 hover:border-blue-700 hover:text-blue-800 text-slate-600 text-xs font-medium px-3 py-2 rounded-lg transition-colors"
            >
              <HiOutlinePencilAlt className="w-4 h-4" />
              Modifier le profil
            </button>
          ) : (
            isOwnProfile && (
              <Link
                to="/resetpwd?role=employee"
                className="flex items-center gap-2 border border-slate-200 hover:border-blue-700 hover:text-blue-800 text-slate-600 text-xs font-medium px-3 py-2 rounded-lg transition-colors"
              >
                <HiOutlineKey className="w-4 h-4" />
                Modifier mon mot de passe
              </Link>
            )
          )}
        </div>

        <div className="p-8 flex flex-col gap-6 max-w-5xl">
          {/* ── CARTE RECTO — Identité professionnelle ── */}
          <section>
            <h2 className="text-xs font-semibold text-slate-400 uppercase tracking-widest mb-3">
              Badge employé — Recto
            </h2>
            <div className="bg-white border border-slate-200 rounded-2xl overflow-hidden">
              <div className="bg-slate-800 h-2 w-full" />
              <div className="p-6 flex gap-6 items-start">
                {/* Photo */}
                <div className="shrink-0 flex flex-col items-center gap-2">
                  <Avatar img={pictureFor(profile.userRole)} bordered size="xl" rounded />
                  <RoleBadge role={profile.userRole} />
                </div>
                {/* Infos pro */}
                <div className="flex-1 grid grid-cols-2 md:grid-cols-3 gap-x-8 gap-y-4">
                  <InfoRow label="Nom" value={profile.lastName} />
                  <InfoRow label="Prénom" value={profile.firstName} />
                  <InfoRow label="Code employé" value={profile.code || profile.userCode} />
                  <InfoRow label="Poste" value={profile.job} />
                  <InfoRow label="Faculté" value={profile.faculty} />
                  <InfoRow label="Département" value={profile.department} />
                  {/* Poste en cours (grâce comprise), sinon le plus récent ; null sans aucun poste */}
                  <InfoRow label="Type de poste" value={contractBadgeOf(profile)} />
                  <InfoRow label="Date de prise de fonction" value={formatStartDate(profile.dateOfTakingOffice)} />
                  <InfoRow label="Contrat" value={profile.contracts} />
                  <InfoRow label="Statut" value={statusOf(profile).label} />
                </div>
                {/* Logo */}
                <div className="shrink-0 hidden md:flex flex-col items-center gap-1 opacity-60">
                  <img src={logo} alt="UA" className="w-12 h-12 object-contain" />
                  <span className="text-xs font-bold text-slate-700 tracking-wide">MyUA</span>
                </div>
              </div>
              <div className="border-t border-slate-100 px-6 py-3 bg-slate-50 flex gap-1 items-center">
                <div className="w-2 h-2 rounded-full bg-slate-700" />
                <span className="text-xs text-slate-400 tracking-wide">Academia — Badge officiel employé</span>
              </div>
            </div>
          </section>

          {/* ── CARTE VERSO — Informations personnelles ── */}
          <section>
            <h2 className="text-xs font-semibold text-slate-400 uppercase tracking-widest mb-3">
              Badge employé — Verso
            </h2>
            <div className="bg-white border border-slate-200 rounded-2xl overflow-hidden">
              <div className="bg-blue-800 h-2 w-full" />
              <div className="p-6 grid grid-cols-2 md:grid-cols-3 gap-x-8 gap-y-4">
                <InfoRow label="Sexe" value={sexeLabel(profile.sexe)} />
                <InfoRow label="Date de naissance" value={profile.birthDay} />
                <InfoRow label="Nationalité" value={profile.nationality} />
                <InfoRow label="Statut légal" value={legalStatusLabel(profile.userStatus)} />
                <InfoRow label="Téléphone" value={displayPhone(profile.phoneNumber)} />
                <InfoRow label="Email professionnel" value={profile.professionalEmail} />
                <InfoRow label="Email personnel" value={profile.personalEmail} />
                <InfoRow label="NAS" value={profile.nas} />
              </div>
              <div className="border-t border-slate-100 px-6 py-3 bg-slate-50">
                <span className="text-xs text-slate-400">Informations confidentielles — usage interne uniquement</span>
              </div>
            </div>
          </section>

          {/* ── Contrats (personnel seulement) ── */}
          {canSeeAll && (
            <section>
              <div className="flex items-center justify-between mb-3">
                <h2 className="text-xs font-semibold text-slate-400 uppercase tracking-widest">Contrats</h2>
                {!isAdminTarget && (
                  <Link
                    to={assignContractPath(targetCode)}
                    className="text-xs font-medium text-blue-700 hover:text-blue-900"
                  >
                    + Attribuer un contrat
                  </Link>
                )}
              </div>
              <div className="bg-white border border-slate-200 rounded-2xl divide-y divide-slate-100">
                {isAdminTarget ? (
                  <p className="px-6 py-4 text-sm text-slate-400">Compte institutionnel : aucun contrat.</p>
                ) : assignments === null ? (
                  <p className="px-6 py-4 text-sm text-slate-400">Chargement...</p>
                ) : assignments.length === 0 ? (
                  <p className="px-6 py-4 text-sm text-slate-400">
                    Aucun contrat attribué : l&apos;employé n&apos;a pas accès à MyUA.
                  </p>
                ) : (
                  assignments.map((a) => {
                    const status = assignmentStatus(a.status);
                    return (
                      <div key={a.contractCode} className="px-6 py-3 flex items-center justify-between gap-4">
                        <div className="min-w-0">
                          <p className="text-sm font-medium text-slate-800 truncate">
                            {a.jobTitle} · {grantedRoleLabel(a.grantedRole)}
                          </p>
                          <p className="text-xs text-slate-400">{periodLabel(a)}</p>
                        </div>
                        <span
                          title={status.hint}
                          className={`text-xs font-medium border px-2 py-0.5 rounded-full whitespace-nowrap ${status.cls}`}
                        >
                          {status.label}
                        </span>
                      </div>
                    );
                  })
                )}
              </div>
            </section>
          )}
        </div>
      </main>

      <ProfileEditModal
        open={openModal}
        onClose={() => setOpenModal(false)}
        sections={EDIT_SECTIONS}
        form={profileModForm}
        onChange={handleModifyChange}
        onSubmit={updateProfile}
        error={editError}
        isSaving={isSaving}
        ageKind="employee"
      />
    </div>
  );
};

export default EmployeeDetails;
