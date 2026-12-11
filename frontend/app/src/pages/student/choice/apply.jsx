import { useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import Select from "react-select";
import { HiArrowLeft, HiExclamation } from "react-icons/hi";
import Sidebar from "../../sidebar/sidebar";
import logo from "../../../assets/img/UA_Logo2.jpg";
import userPicture from "../../../assets/img/User_Icon.png";
import PaymentForm from "../../../components/payment";
import { PROGRAM_STATUS } from "../../../utils/programStatus.util";
import { APPLICATION_FEE, applicationTotal } from "../../../utils/fees.util";
import { applyToProgramsS, getMyApplicationsS, getProgramsS } from "../../../services/program.service";
import { gradeLabel } from "../../../utils/grades.utill";

// Règle du back (3 candidatures vivantes max) : affichage seulement, le back reste juge
const MAX_LIVE_APPLICATIONS = 3;
const LIVE = [PROGRAM_STATUS.Pending, PROGRAM_STATUS.Accepted, PROGRAM_STATUS.Enrolled];

const ApplyPrograms = ({ user, refreshUser }) => {
  const navigate = useNavigate();
  const isActive = user?.phase === "active";

  const [programs, setPrograms] = useState([]); // tous les programmes
  const [mine, setMine] = useState([]); // mes candidatures
  const [selected, setSelected] = useState([]); // options react-select
  const [step, setStep] = useState("select"); // "select" | "pay"
  const [isLoading, setIsLoading] = useState(true);
  const [isPaying, setIsPaying] = useState(false);
  const [error, setError] = useState(null);

  useEffect(() => {
    let cancelled = false;
    Promise.all([getProgramsS(), getMyApplicationsS()])
      .then(([all, apps]) => {
        if (cancelled) return;
        if (!apps.success) {
          setError(apps.message);
          return;
        }
        setPrograms(all);
        setMine(apps.programs ?? []);
      })
      .catch((e) => {
        console.error(e);
        if (!cancelled) setError("Impossible de charger les programmes.");
      })
      .finally(() => {
        if (!cancelled) setIsLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, []);

  const liveCount = mine.filter((p) => LIVE.includes(p.status)).length;
  const slots = Math.max(0, MAX_LIVE_APPLICATIONS - liveCount);

  // On ne repostule jamais au même programme, quel que soit son statut
  const options = useMemo(() => {
    const already = new Set(mine.map((p) => p.title));
    return programs
      .filter((p) => !already.has(p.title))
      .map((p) => ({ value: p.title, label: `${p.title} | ${gradeLabel(p.grade)} : ${p.programName}` }));
  }, [programs, mine]);

  const titles = selected.map((o) => o.value);
  const total = applicationTotal(titles.length);

  const pay = async () => {
    setIsPaying(true);
    setError(null);
    try {
      const res = await applyToProgramsS(titles);
      if (!res.success) {
        setError(res.message ?? "La candidature a échoué.");
        setStep("select");
        return;
      }
      await refreshUser();
      navigate("/applications", { replace: true });
    } catch (e) {
      console.error(e);
      setError(e.response?.data?.message ?? "Impossible de contacter le serveur.");
      setStep("select");
    } finally {
      setIsPaying(false);
    }
  };

  const content = (
    <div className="flex flex-col gap-5">
      <button
        onClick={() => navigate("/applications")}
        className="self-start flex items-center gap-1.5 text-xs text-slate-400 hover:text-blue-700 transition-colors"
      >
        <HiArrowLeft className="w-3.5 h-3.5" /> Mes candidatures
      </button>

      <div>
        <h1 className="text-lg font-bold text-slate-900">Postuler à un programme</h1>
        <p className="text-sm text-slate-500 mt-1">
          {APPLICATION_FEE} $ de frais de dossier par programme. Il vous reste {slots} candidature{slots > 1 ? "s" : ""}{" "}
          possible{slots > 1 ? "s" : ""}.
        </p>
      </div>

      {error && (
        <div className="flex items-center gap-2 border rounded-xl px-4 py-3 text-sm bg-red-50 border-red-200 text-red-700">
          <HiExclamation className="w-4 h-4 shrink-0" />
          {error}
        </div>
      )}

      {isLoading && <p className="text-sm text-slate-400">Chargement…</p>}

      {!isLoading && slots === 0 && (
        <div className="bg-amber-50 border border-amber-200 text-amber-900 rounded-xl px-5 py-4 text-sm">
          Vous avez déjà {MAX_LIVE_APPLICATIONS} candidatures en cours. Vous pourrez postuler de nouveau lorsque
          l&apos;une d&apos;elles sera refusée ou déclinée.
        </div>
      )}

      {!isLoading && slots > 0 && step === "select" && (
        <>
          <div className="bg-white border border-slate-200 rounded-xl p-6">
            <Select
              isMulti
              options={options}
              value={selected}
              onChange={(v) => setSelected(v.slice(0, slots))}
              isOptionDisabled={() => selected.length >= slots}
              placeholder="Rechercher et sélectionner un programme..."
              noOptionsMessage={() => "Aucun programme disponible"}
              styles={{
                control: (b) => ({
                  ...b,
                  borderColor: "#cbd5e1",
                  borderRadius: "0.5rem",
                  fontSize: "0.875rem",
                  minHeight: "42px",
                }),
                menu: (b) => ({ ...b, fontSize: "0.875rem", zIndex: 50 }),
              }}
            />
            <p className="text-xs text-slate-500 mt-3">
              {titles.length === 0
                ? "Aucun programme sélectionné."
                : `Total : ${total} $ (${titles.length} × ${APPLICATION_FEE} $)`}
            </p>
          </div>
          <button
            disabled={titles.length === 0}
            onClick={() => setStep("pay")}
            className="bg-blue-800 hover:bg-blue-900 disabled:opacity-40 disabled:cursor-not-allowed text-white font-medium px-5 py-2.5 rounded-lg text-sm transition-colors"
          >
            Continuer vers le paiement
          </button>
        </>
      )}

      {step === "pay" && (
        <>
          <div className="bg-white border border-slate-200 rounded-xl p-5 text-sm">
            {titles.map((t) => (
              <div key={t} className="flex justify-between text-slate-600 py-1">
                <span>Frais d&apos;étude — {t}</span>
                <span>{APPLICATION_FEE} $</span>
              </div>
            ))}
            <div className="border-t border-slate-100 pt-2 mt-1 flex justify-between font-semibold text-slate-900">
              <span>Total</span>
              <span>{total} $</span>
            </div>
          </div>
          <PaymentForm
            total={total}
            isLoading={isPaying}
            defaultName={`${user?.firstName ?? ""} ${user?.lastName ?? ""}`.trim()}
            onPay={pay}
          />
          <button
            onClick={() => setStep("select")}
            disabled={isPaying}
            className="self-start text-xs text-slate-400 hover:text-slate-700"
          >
            ← Modifier ma sélection
          </button>
        </>
      )}
    </div>
  );

  if (isActive) {
    return (
      <div className="flex h-screen bg-slate-50 overflow-hidden">
        <Sidebar user={user} profilePic={userPicture} />
        <main className="flex-1 overflow-y-auto">
          <div className="p-8 max-w-3xl">{content}</div>
        </main>
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-slate-50">
      <header className="bg-white border-b border-slate-200 sticky top-0 z-10">
        <div className="max-w-3xl mx-auto px-6 h-16 flex items-center gap-3">
          <img src={logo} alt="UA Logo" className="h-8 w-auto object-contain" />
          <span className="font-semibold text-slate-800 text-sm uppercase tracking-wide hidden sm:block">
            MyUA Academia — Postuler
          </span>
        </div>
      </header>
      <main className="max-w-3xl mx-auto px-6 py-8">{content}</main>
    </div>
  );
};

export default ApplyPrograms;
