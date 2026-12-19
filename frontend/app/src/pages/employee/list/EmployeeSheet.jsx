import { useEffect } from "react";
import { Popconfirm, Switch } from "antd";
import { HiDocumentText, HiFolderOpen, HiMail, HiPhone, HiUser } from "react-icons/hi";
import { STATUS_DOT, contractBadgeOf, isAdminAccount, statusOf } from "../../../utils/employee.util";
import { displayPhone } from "../../../utils/phone.util";

const ACTION = "w-full flex items-center gap-3 px-1 py-3 border-t border-slate-100 text-sm text-slate-800 text-left";

// Volet en bas de l'écran (téléphone) : contacter l'employé, ouvrir son contrat ou son dossier, suspendre son compte.
// z-[60] : au-dessus du bouton flottant du menu (z-50), qui cachait l'interrupteur
const EmployeeSheet = ({ emp, onClose, onContract, onFile, onSuspend, toggling }) => {
  const status = statusOf(emp);
  const isAdmin = isAdminAccount(emp);
  const badge = contractBadgeOf(emp);

  useEffect(() => {
    const onKey = (e) => e.key === "Escape" && onClose();
    document.addEventListener("keydown", onKey);
    return () => document.removeEventListener("keydown", onKey);
  }, [onClose]);

  return (
    <div className="fixed inset-0 z-[60] flex flex-col justify-end">
      <button type="button" aria-label="Fermer" onClick={onClose} className="absolute inset-0 bg-slate-900/30" />
      <div
        role="dialog"
        aria-modal="true"
        aria-label={`${emp.firstName} ${emp.lastName}`}
        className="relative bg-white rounded-t-2xl px-5 pt-2.5 pb-6 shadow-xl"
      >
        <div className="w-10 h-1 bg-slate-300 rounded-full mx-auto mb-3" aria-hidden="true" />
        <div className="flex items-center gap-3 pb-3">
          <div
            className="w-10 h-10 rounded-full bg-slate-200 flex items-center justify-center shrink-0"
            aria-hidden="true"
          >
            <HiUser className="w-6 h-6 text-slate-400" />
          </div>
          <div className="min-w-0">
            <p className="font-semibold text-slate-900 truncate">
              {emp.firstName} {emp.lastName} <span className="font-mono text-xs text-slate-500">· {emp.code}</span>
            </p>
            <p className="text-xs text-slate-500 truncate flex items-center gap-1.5">
              <span className={`w-2 h-2 rounded-full shrink-0 ${STATUS_DOT[status.tone]}`} aria-hidden="true" />
              {[status.label, badge].filter(Boolean).join(" · ")}
            </p>
          </div>
        </div>

        {emp.phoneNumber && (
          <a href={`tel:${emp.phoneNumber}`} className={ACTION}>
            <HiPhone className="w-5 h-5 text-slate-400" /> Appeler · {displayPhone(emp.phoneNumber)}
          </a>
        )}
        {emp.professionalEmail && (
          <a href={`mailto:${emp.professionalEmail}`} className={ACTION}>
            <HiMail className="w-5 h-5 text-slate-400" /> Écrire · {emp.professionalEmail}
          </a>
        )}
        <button type="button" onClick={onContract} className={ACTION}>
          <HiDocumentText className="w-5 h-5 text-slate-400" /> Contrat
        </button>
        <button type="button" onClick={onFile} className={ACTION}>
          <HiFolderOpen className="w-5 h-5 text-slate-400" /> Dossier
        </button>
        <div
          className="flex items-center justify-between px-1 pt-3 border-t border-slate-100 text-sm text-slate-800"
          title={isAdmin ? "Le compte admin ne peut pas être suspendu" : undefined}
        >
          <span>Compte actif</span>
          {emp.isSuspended ? (
            <Switch
              checked={false}
              loading={toggling}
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
              <Switch checked loading={toggling} disabled={isAdmin} aria-label={`Suspendre ${emp.code}`} />
            </Popconfirm>
          )}
        </div>
      </div>
    </div>
  );
};

export default EmployeeSheet;
