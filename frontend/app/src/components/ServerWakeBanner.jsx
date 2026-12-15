import { useCallback, useEffect, useRef, useState } from "react";
import { HiExclamation, HiRefresh } from "react-icons/hi";
import { checkHealthS } from "../services/health.service";
import { startServerWake } from "../utils/serverWake.util";

// Bandeau en haut, pleine largeur, pendant le réveil du serveur gratuit. Il ne bloque rien : le visiteur
// continue de lire. Il est dans le flux de la page (pas en position fixe) : il pousse la page vers le bas
// au lieu de cacher son en-tête.
const ServerWakeBanner = () => {
  const [state, setState] = useState("checking");
  const [detail, setDetail] = useState(null);
  const stopRef = useRef(null);

  const start = useCallback(() => {
    stopRef.current?.();
    setDetail(null);
    stopRef.current = startServerWake({
      check: checkHealthS,
      onState: (next, message) => {
        setState(next);
        setDetail(message ?? null);
      },
    });
  }, []);

  useEffect(() => {
    start();
    return () => stopRef.current?.();
  }, [start]);

  if (state === "waking") {
    return (
      <div className="flex justify-center bg-blue-50 border-b border-blue-200 px-4 py-2">
        <p role="status" className="flex items-center gap-2 text-sm text-blue-800">
          <span
            className="h-3.5 w-3.5 shrink-0 animate-spin rounded-full border-2 border-blue-300 border-t-blue-800"
            aria-hidden="true"
          />
          Réveil du serveur (hébergement gratuit), environ 30 à 60 secondes…
        </p>
      </div>
    );
  }

  if (state === "down") {
    return (
      <div className="flex justify-center bg-red-50 border-b border-red-200 px-4 py-2">
        <div role="alert" className="flex flex-wrap items-center justify-center gap-x-3 gap-y-1 text-sm text-red-700">
          <span>
            <HiExclamation className="inline w-4 h-4 mr-1.5 -mt-0.5" aria-hidden="true" />
            Le serveur ne répond pas. Réessayez dans quelques minutes.
            {detail && <span className="text-red-600"> ({detail})</span>}
          </span>
          <button
            type="button"
            onClick={start}
            className="flex items-center gap-1 rounded-lg border border-red-300 bg-white px-2.5 py-1 text-xs font-semibold hover:bg-red-100"
          >
            <HiRefresh className="w-3.5 h-3.5" aria-hidden="true" />
            Réessayer
          </button>
        </div>
      </div>
    );
  }

  return null;
};

export default ServerWakeBanner;
