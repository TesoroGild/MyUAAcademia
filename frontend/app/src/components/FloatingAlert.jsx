import { HiCheck, HiExclamation, HiExternalLink, HiX } from "react-icons/hi";

// Message de retour d'un formulaire (succès, erreur, avertissement), en position fixe :
// il s'affiche en haut de la partie de l'écran que l'utilisateur regarde, même s'il a fait défiler
// la page, au lieu de rester tout en haut du formulaire, hors de vue.

const STYLES = {
  success: "bg-green-50 border-green-200 text-green-700",
  error: "bg-red-50 border-red-200 text-red-700",
  warning: "bg-amber-50 border-amber-200 text-amber-700",
};

const ICONS = { success: HiCheck, error: HiX, warning: HiExclamation };

// Un message. `action` : { label, fn }, par exemple « Voir le dossier » après une création.
export const AlertCard = ({ type, message, action, onClose }) => {
  const Icon = ICONS[type] ?? HiX;
  return (
    <div
      role={type === "error" ? "alert" : "status"}
      className={`pointer-events-auto w-full max-w-xl flex items-center gap-3 border rounded-xl px-4 py-3 text-sm shadow-lg ${STYLES[type] ?? STYLES.error}`}
    >
      <Icon className="w-4 h-4 shrink-0" aria-hidden="true" />
      <span className="flex-1">{message}</span>
      {action && (
        // type="button" : le message est souvent rendu dans un <form>, qu'un bouton par défaut soumettrait
        <button
          type="button"
          onClick={action.fn}
          className="flex items-center gap-1 text-xs font-semibold underline hover:no-underline shrink-0"
        >
          <HiExternalLink className="w-3.5 h-3.5" aria-hidden="true" />
          {action.label}
        </button>
      )}
      {onClose && (
        <button
          type="button"
          onClick={onClose}
          aria-label="Fermer le message"
          className="shrink-0 opacity-60 hover:opacity-100"
        >
          <HiX className="w-3.5 h-3.5" aria-hidden="true" />
        </button>
      )}
    </div>
  );
};

// Zone fixe, en haut et centrée, sous la barre de titre des pages (h-16). Plusieurs messages s'empilent.
// pointer-events-none : la zone vide autour des messages ne bloque pas les clics sur la page.
export const FloatingAlertStack = ({ children }) => (
  <div className="fixed inset-x-0 top-20 z-50 flex flex-col items-center gap-2 px-4 pointer-events-none">
    {children}
  </div>
);

const FloatingAlert = (props) => (
  <FloatingAlertStack>
    <AlertCard {...props} />
  </FloatingAlertStack>
);

export default FloatingAlert;
