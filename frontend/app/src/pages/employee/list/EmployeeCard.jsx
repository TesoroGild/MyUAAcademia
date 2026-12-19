import { useEffect, useRef } from "react";
import { Popconfirm, Switch } from "antd";
import { HiDotsVertical, HiDocumentText, HiFolderOpen, HiUser } from "react-icons/hi";
import { contractBadgeOf, formatStartDate, isAdminAccount, positionOf, statusOf } from "../../../utils/employee.util";
import { displayPhone } from "../../../utils/phone.util";

const TONE = {
  green: "bg-green-50 text-green-700 border-green-100",
  amber: "bg-amber-50 text-amber-700 border-amber-100",
  red: "bg-red-50 text-red-700 border-red-100",
  slate: "bg-slate-100 text-slate-500 border-slate-200",
  purple: "bg-purple-50 text-purple-700 border-purple-100",
};

const OFFER_TONE = {
  Permanent: "bg-violet-50 text-violet-700",
  FixedTerm: "bg-blue-50 text-blue-700",
  Replacement: "bg-blue-50 text-blue-700",
  Temporary: "bg-cyan-50 text-cyan-700",
  Seasonal: "bg-cyan-50 text-cyan-700",
  Internship: "bg-pink-50 text-pink-700",
};

const InfoRow = ({ label, children }) => (
  <div className="flex justify-between gap-3 py-0.5">
    <span className="text-slate-400 shrink-0">{label}</span>
    <span className="text-slate-700 truncate text-right">{children || "—"}</span>
  </div>
);

// Carte d'un employé. Un clic sur la carte (ou sur ⋮) ouvre un petit menu : Contrat, Dossier, et l'interrupteur
// du compte (suspendre demande une confirmation ; le compte admin ne se suspend pas).
const EmployeeCard = ({ emp, menuOpen, onToggleMenu, onCloseMenu, onContract, onFile, onSuspend, toggling }) => {
  const ref = useRef(null);
  const status = statusOf(emp);
  const isAdmin = isAdminAccount(emp);
  const position = positionOf(emp);
  const badge = contractBadgeOf(emp);

  // Fermer au clic à l'extérieur ou avec Échap ; la confirmation d'antd s'affiche hors de la carte
  useEffect(() => {
    if (!menuOpen) return undefined;
    const onDown = (e) => {
      if (ref.current?.contains(e.target) || e.target.closest?.(".ant-popover")) return;
      onCloseMenu();
    };
    const onKey = (e) => e.key === "Escape" && onCloseMenu();
    document.addEventListener("mousedown", onDown);
    document.addEventListener("keydown", onKey);
    return () => {
      document.removeEventListener("mousedown", onDown);
      document.removeEventListener("keydown", onKey);
    };
  }, [menuOpen, onCloseMenu]);

  return (
    <article
      ref={ref}
      aria-label={`${emp.firstName} ${emp.lastName}`}
      onClick={onToggleMenu}
      className="relative bg-white border border-slate-200 rounded-xl px-5 py-4 cursor-pointer hover:border-slate-300 transition-colors"
    >
      <div className="flex items-start justify-between">
        <span
          title={status.hint}
          className={`text-xs font-medium border px-2 py-0.5 rounded-full whitespace-nowrap ${TONE[status.tone]}`}
        >
          ● {status.label}
        </span>
        <button
          type="button"
          aria-label={`Actions pour ${emp.code}`}
          aria-expanded={menuOpen}
          onClick={(e) => {
            e.stopPropagation();
            onToggleMenu();
          }}
          className="w-8 h-8 flex items-center justify-center rounded-lg border border-slate-200 text-slate-500 hover:bg-slate-50"
        >
          <HiDotsVertical className="w-4 h-4" />
        </button>
      </div>

      {menuOpen && (
        <div
          role="menu"
          onClick={(e) => e.stopPropagation()}
          className="absolute right-5 top-14 z-20 w-52 bg-white border border-slate-200 rounded-lg shadow-lg text-sm"
        >
          <button
            type="button"
            role="menuitem"
            onClick={onContract}
            className="w-full flex items-center gap-2 px-3 py-2.5 hover:bg-slate-50 text-slate-700"
          >
            <HiDocumentText className="w-4 h-4 text-slate-400" /> Contrat
          </button>
          <button
            type="button"
            role="menuitem"
            onClick={onFile}
            className="w-full flex items-center gap-2 px-3 py-2.5 border-t border-slate-100 hover:bg-slate-50 text-slate-700"
          >
            <HiFolderOpen className="w-4 h-4 text-slate-400" /> Dossier
          </button>
          <div
            className="flex items-center justify-between gap-2 px-3 py-2.5 border-t border-slate-100 text-slate-700"
            title={isAdmin ? "Le compte admin ne peut pas être suspendu" : undefined}
          >
            <span>Compte actif</span>
            {emp.isSuspended ? (
              <Switch
                checked={false}
                loading={toggling}
                size="small"
                aria-label={`Réactiver ${emp.code}`}
                onChange={() => onSuspend(false)}
              />
            ) : (
              <Popconfirm
                title="Suspendre ce compte ?"
                description="L'employé n'aura plus accès à MyUA."
                okText="Suspendre"
                cancelText="Annuler"
                okButtonProps={{ danger: true }}
                onConfirm={() => onSuspend(true)}
                disabled={isAdmin}
              >
                <Switch
                  checked
                  loading={toggling}
                  size="small"
                  disabled={isAdmin}
                  aria-label={`Suspendre ${emp.code}`}
                />
              </Popconfirm>
            )}
          </div>
        </div>
      )}

      <div className="flex flex-col items-center text-center mt-1">
        {/* Pas de photo pour les employés : icône par défaut */}
        <div
          className="w-[72px] h-[72px] rounded-full bg-slate-200 flex items-center justify-center"
          aria-hidden="true"
        >
          <HiUser className="w-10 h-10 text-slate-400" />
        </div>
        <p className="mt-2.5 font-semibold text-slate-900 text-[15px] leading-tight">
          {emp.firstName} {emp.lastName}
        </p>
        <p className="font-mono text-xs text-slate-500 mt-0.5 flex items-center gap-1.5">
          {emp.code}
          {emp.isDemo && (
            <span className="font-sans text-[10px] font-semibold uppercase tracking-wide bg-slate-100 text-slate-500 rounded px-1.5 py-0.5">
              Démo
            </span>
          )}
        </p>
        <p className="text-[13px] text-slate-500 mt-1">{position ?? (isAdmin ? "Administration" : "Aucun poste")}</p>
        {badge && (
          <span
            className={`mt-2 text-xs px-2.5 py-0.5 rounded-full ${OFFER_TONE[emp.typeOfOffer] ?? "bg-slate-100 text-slate-600"}`}
          >
            {badge}
          </span>
        )}
      </div>

      <div className="border-t border-slate-100 mt-3.5 pt-2.5 text-[13px]">
        <InfoRow label="Courriel">{emp.professionalEmail}</InfoRow>
        <InfoRow label="Téléphone">{displayPhone(emp.phoneNumber)}</InfoRow>
        <InfoRow label="En poste depuis">{formatStartDate(emp.dateOfTakingOffice)}</InfoRow>
      </div>
    </article>
  );
};

export default EmployeeCard;
