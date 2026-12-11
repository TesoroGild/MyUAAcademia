import { useMemo, useState } from "react";
import { HiCheck, HiExclamation, HiX, HiClipboardCopy } from "react-icons/hi";
import { copySessionS } from "../../../services/course.service";
import { getCopySources, getCopyTargets, sessionLabel } from "../../../utils/sessions.util";

const selectCls =
  "border border-slate-300 rounded-lg px-3 py-2.5 text-sm text-slate-900 focus:outline-none focus:ring-2 focus:ring-blue-700 w-full bg-white";

// Le back renvoie déjà un message en français : ces textes ne servent que de secours
const FALLBACK = {
  UNKNOWN_SESSION: "Session inconnue.",
  SAME_SESSION: "La session de départ et d'arrivée sont identiques.",
  NOTHING_TO_COPY: "Aucune séance à copier dans la session de départ.",
  TARGET_SESSION_CLOSED: "La session d'arrivée a déjà commencé : ses séances ne sont plus modifiables.",
  TARGET_SESSION_TOO_FAR: "La session d'arrivée est trop lointaine (jusqu'à l'année prochaine).",
};

const toKey = ({ session, year }) => `${session}|${year}`;
const fromKey = (key) => {
  const [session, year] = key.split("|");
  return { session, year };
};
const labelOf = (key) => sessionLabel(fromKey(key));

const Banner = ({ type, children }) => {
  const style = {
    success: "bg-green-50 border-green-200 text-green-700",
    warning: "bg-amber-50 border-amber-200 text-amber-700",
    error: "bg-red-50 border-red-200 text-red-700",
  }[type];
  const Icon = type === "success" ? HiCheck : type === "warning" ? HiExclamation : HiX;
  return (
    <div className={`flex items-start gap-2 border rounded-lg px-4 py-3 text-sm ${style}`}>
      <Icon className="w-4 h-4 shrink-0 mt-0.5" />
      <div className="flex-1">{children}</div>
    </div>
  );
};

// Résumé affiché après une copie réussie
const Result = ({ result }) => {
  if (result.copied === 0) {
    return (
      <Banner type="warning">Rien à copier : toutes les séances existent déjà dans la session d&apos;arrivée.</Banner>
    );
  }
  return (
    <div className="flex flex-col gap-2">
      <Banner type="success">
        {result.copied} séance(s) copiée(s)
        {result.withoutProfessor > 0 && `, dont ${result.withoutProfessor} sans professeur (à réassigner)`}.
      </Banner>
      {result.skipped?.length > 0 && (
        <Banner type="warning">
          <p className="font-medium">{result.skipped.length} séance(s) sautée(s) : salle déjà prise à ce créneau</p>
          <ul className="list-disc ml-5 mt-1 text-xs">
            {result.skipped.map((s) => (
              <li key={s}>{s}</li>
            ))}
          </ul>
        </Banner>
      )}
    </div>
  );
};

// Panneau « Copier une session » : reprend l'horaire d'une session précédente pour préparer une nouvelle
const SessionCopyPanel = ({ onCopied }) => {
  const sources = useMemo(() => getCopySources().map(toKey), []);
  const targets = useMemo(() => getCopyTargets().map(toKey), []);

  const [to, setTo] = useState(targets[0] ?? "");
  // Départ par défaut : la même session, un an plus tôt (Hiver 2027 ← Hiver 2026)
  const [from, setFrom] = useState(() => {
    if (!targets[0]) return "";
    const { session, year } = fromKey(targets[0]);
    const sameLastYear = `${session}|${Number(year) - 1}`;
    return sources.includes(sameLastYear) ? sameLastYear : "";
  });
  const [keepProfessors, setKeepProfessors] = useState(true);
  const [confirming, setConfirming] = useState(false);
  const [isLoading, setIsLoading] = useState(false);
  const [result, setResult] = useState(null);
  const [error, setError] = useState(null);

  const fromOptions = sources.filter((k) => k !== to);

  const reset = () => {
    setConfirming(false);
    setResult(null);
    setError(null);
  };

  const changeTo = (key) => {
    setTo(key);
    if (key === from) setFrom("");
    reset();
  };

  const changeFrom = (key) => {
    setFrom(key);
    reset();
  };

  const submit = async () => {
    setIsLoading(true);
    setError(null);
    setResult(null);
    const f = fromKey(from);
    const t = fromKey(to);
    const res = await copySessionS({
      fromSession: f.session,
      fromYear: String(f.year),
      toSession: t.session,
      toYear: String(t.year),
      keepProfessors,
    });
    setIsLoading(false);
    setConfirming(false);
    if (res.success) {
      setResult(res);
      onCopied?.();
    } else {
      setError(res.message || FALLBACK[res.code] || "La copie a échoué. Veuillez réessayer.");
    }
  };

  return (
    <div className="bg-white border border-slate-200 rounded-xl p-6 flex flex-col gap-4">
      <div>
        <p className="text-sm font-semibold text-slate-900">Copier une session</p>
        <p className="text-xs text-slate-400 mt-0.5">
          Reprend les séances d&apos;une session précédente pour préparer une nouvelle session. Vous pourrez ensuite les
          ajuster.
        </p>
      </div>

      <div className="flex flex-col gap-4">
        <div className="flex flex-col gap-1.5">
          <label htmlFor="copy-from" className="text-xs font-semibold text-slate-500 uppercase tracking-wide">
            Session de départ
          </label>
          <select id="copy-from" className={selectCls} value={from} onChange={(e) => changeFrom(e.target.value)}>
            <option value="">Sélectionner</option>
            {fromOptions.map((k) => (
              <option key={k} value={k}>
                {labelOf(k)}
              </option>
            ))}
          </select>
        </div>
        <div className="flex flex-col gap-1.5">
          <label htmlFor="copy-to" className="text-xs font-semibold text-slate-500 uppercase tracking-wide">
            Session d&apos;arrivée
          </label>
          <select id="copy-to" className={selectCls} value={to} onChange={(e) => changeTo(e.target.value)}>
            <option value="">Sélectionner</option>
            {targets.map((k) => (
              <option key={k} value={k}>
                {labelOf(k)}
              </option>
            ))}
          </select>
        </div>
      </div>

      <label className="flex items-center gap-2 text-sm text-slate-700">
        <input type="checkbox" checked={keepProfessors} onChange={(e) => setKeepProfessors(e.target.checked)} />
        Garder les professeurs
      </label>

      {error && <Banner type="error">{error}</Banner>}
      {result && <Result result={result} />}

      {confirming ? (
        <div className="flex flex-col gap-3 bg-blue-50 border border-blue-100 rounded-lg p-4">
          <p className="text-sm text-blue-900">
            Copier les séances de {labelOf(from)} vers {labelOf(to)} ?
          </p>
          <div className="flex gap-2">
            <button
              type="button"
              onClick={submit}
              disabled={isLoading}
              className="bg-blue-800 hover:bg-blue-900 disabled:opacity-50 text-white text-sm font-medium rounded-lg px-4 py-2"
            >
              {isLoading ? "Copie en cours..." : "Confirmer"}
            </button>
            <button
              type="button"
              onClick={() => setConfirming(false)}
              disabled={isLoading}
              className="border border-slate-300 text-slate-700 text-sm font-medium rounded-lg px-4 py-2"
            >
              Annuler
            </button>
          </div>
        </div>
      ) : (
        <button
          type="button"
          onClick={() => setConfirming(true)}
          disabled={!from || !to}
          className="flex items-center justify-center gap-2 bg-blue-800 hover:bg-blue-900 disabled:bg-slate-200 disabled:text-slate-400 text-white text-sm font-medium rounded-lg py-2.5"
        >
          <HiClipboardCopy className="w-4 h-4" /> Copier les séances
        </button>
      )}
    </div>
  );
};

export default SessionCopyPanel;
