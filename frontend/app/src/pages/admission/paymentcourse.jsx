import Sidebar from "../sidebar/sidebar.jsx";
import userPicture from "../../assets/img/User_Icon.png";
import { useMemo, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { format } from "date-fns";
import { fr } from "date-fns/locale";
import { HiArrowLeft, HiClock, HiCreditCard, HiLockClosed } from "react-icons/hi";
import { payBill } from "../../services/bill.service.js";
import { calcTotal } from "../../utils/bill.util";
import FloatingAlert from "../../components/FloatingAlert";
import PaymentAmountDialog from "./PaymentAmountDialog";

// Même format que la page des factures : « 800.00 $ »
const money = (value) => `${Number(value || 0).toFixed(2)} $`;
const formatDate = (value) => format(new Date(value), "d MMMM yyyy", { locale: fr });

// Frais de retard annoncés sur la facture (montant fixe, affiché seulement)
const LATE_FEE = 52;

const Line = ({ label, value, negative = false }) => (
  <div className="flex items-center justify-between py-2.5 text-sm">
    <dt className="text-slate-600">{label}</dt>
    <dd className="font-medium text-slate-900 tabular-nums">
      {negative && value > 0 ? "− " : ""}
      {money(value)}
    </dd>
  </div>
);

// Champ de carte désactivé : la démo ne demande aucune donnée de carte
const CardField = ({ id, label, placeholder, className = "" }) => (
  <div className={className}>
    <label htmlFor={id} className="mb-1 block text-xs font-medium text-slate-500">
      {label}
    </label>
    <input
      id={id}
      type="text"
      placeholder={placeholder}
      className="block w-full rounded-lg border border-slate-200 bg-slate-100 px-3 py-2 text-sm text-slate-400 placeholder:text-slate-400 cursor-not-allowed"
    />
  </div>
);

const PaymentCourse = ({ user }) => {
  const location = useLocation();
  const navigate = useNavigate();
  const bill = location.state.billToDisplay;

  const total = useMemo(() => calcTotal(bill), [bill]);
  const due = total - (bill?.amountPaid || 0);
  const isPaid = due <= 0;

  // Fenêtre « combien voulez-vous payer ? » et refus du back affiché dedans
  const [dialogOpen, setDialogOpen] = useState(false);
  const [payError, setPayError] = useState(null);
  const [loading, setLoading] = useState(false);
  const [serverDown, setServerDown] = useState(false);

  // Paiement simulé : l'étudiant choisit le montant (au plus le solde dû). Le back enregistre le montant payé
  // cumulé, donc on envoie déjà payé + montant. La facture affichée n'est pas modifiée avant la réponse.
  const pay = async (amount) => {
    setLoading(true);
    setPayError(null);
    try {
      const response = await payBill({
        sessionStudy: bill.sessionStudy,
        yearStudy: bill.yearStudy,
        permanentCode: bill.permanentCode,
        amountPaid: Math.round(((bill.amountPaid || 0) + amount) * 100) / 100,
      });

      if (response.success) {
        navigate("/bill/courses", { state: { paymentMessage: response.message ?? "Paiement enregistré." } });
      } else {
        // Refus : la fenêtre reste ouverte avec le message du back, rien n'est compté
        setPayError(response.message);
      }
    } catch {
      setServerDown(true);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="flex h-screen bg-slate-50">
      <Sidebar user={user} profilePic={userPicture} />

      <main className="flex-1 overflow-y-auto">
        {/* Top bar */}
        <div className="h-16 bg-white border-b border-slate-200 flex items-center px-8 sticky top-0 z-10">
          <div>
            <p className="text-sm font-semibold text-slate-900">Paiement de facture</p>
            <p className="text-xs text-slate-400">
              {bill.sessionStudy} {bill.yearStudy}
            </p>
          </div>
        </div>

        {serverDown && (
          <FloatingAlert
            type="warning"
            message="Impossible de contacter le serveur. Veuillez réessayer."
            onClose={() => setServerDown(false)}
          />
        )}

        {/* pb-24 sous lg : le bouton rond du menu ne cache pas le bas de la page */}
        <div className="p-6 pb-24 lg:p-8 flex flex-col gap-6 max-w-5xl">
          <Link
            to="/bill/courses"
            className="inline-flex w-fit items-center gap-1.5 text-sm text-slate-500 hover:text-blue-800"
          >
            <HiArrowLeft className="w-4 h-4" aria-hidden="true" />
            Retour à mes factures
          </Link>

          <div className="grid gap-6 lg:grid-cols-5">
            {/* ── Détail de la facture ── */}
            <section className="lg:col-span-3 bg-white border border-slate-200 rounded-xl p-6">
              <div className="flex items-start justify-between gap-4">
                <div>
                  <h2 className="text-base font-semibold text-slate-900">
                    Facture {bill.sessionStudy} {bill.yearStudy}
                  </h2>
                  {bill.dateOfIssue && (
                    <p className="text-xs text-slate-400 mt-0.5">Émise le {formatDate(bill.dateOfIssue)}</p>
                  )}
                </div>
                <span
                  className={`shrink-0 rounded-full px-2.5 py-1 text-xs font-medium ${
                    isPaid ? "bg-green-50 text-green-700" : "bg-amber-50 text-amber-700"
                  }`}
                >
                  {isPaid ? "Réglée" : "À payer"}
                </span>
              </div>

              <dl className="mt-4 divide-y divide-slate-100">
                <Line label="Cours" value={bill.amount} />
                <Line label="Frais généraux" value={bill.generalExpenses} />
                <Line label="Frais d'administration sportive" value={bill.sportsAdministrationFees} />
                <Line label="Assurance dentaire" value={bill.dentalInsurance} />
                <Line label="Frais d'assurance" value={bill.insuranceFees} />
                <Line label="Remboursements et ajustements" value={bill.refundsAndAdjustments} negative />
              </dl>

              <dl className="mt-2 border-t border-slate-200 pt-2">
                <Line label="Total" value={total} />
                <Line label="Déjà payé" value={bill.amountPaid} negative />
                <div className="mt-2 flex items-center justify-between rounded-lg bg-slate-50 px-4 py-3">
                  <dt className="text-sm font-semibold text-slate-900">Solde dû</dt>
                  <dd className="text-lg font-bold text-slate-900 tabular-nums">{money(Math.max(due, 0))}</dd>
                </div>
              </dl>
            </section>

            {/* ── Échéance et paiement ── */}
            <div className="lg:col-span-2 flex flex-col gap-6">
              {bill.deadLine && !isPaid && (
                <section className="flex gap-3 rounded-xl border border-amber-200 bg-amber-50 p-4">
                  <HiClock className="w-5 h-5 shrink-0 text-amber-600" aria-hidden="true" />
                  <div>
                    <p className="text-sm font-semibold text-amber-900">À payer avant le {formatDate(bill.deadLine)}</p>
                    <p className="text-xs text-amber-800 mt-1">
                      Après cette date, des frais de {money(LATE_FEE)} s&apos;ajoutent à la session suivante.
                    </p>
                  </div>
                </section>
              )}

              <section className="bg-white border border-slate-200 rounded-xl p-6 flex flex-col gap-4">
                <div className="flex items-center gap-2">
                  <HiCreditCard className="w-5 h-5 text-slate-400" aria-hidden="true" />
                  <h2 className="text-base font-semibold text-slate-900">Paiement</h2>
                </div>

                {/* Démo : les champs de carte sont désactivés, pour qu'aucune vraie donnée ne soit saisie par erreur */}
                <p id="card-demo-note" className="flex gap-2 rounded-lg bg-amber-50 px-3 py-2 text-xs text-amber-800">
                  <HiLockClosed className="w-4 h-4 shrink-0" aria-hidden="true" />
                  Démo : le paiement réel n&apos;est pas en place, aucune donnée de carte n&apos;est demandée.
                </p>

                <fieldset disabled aria-describedby="card-demo-note" className="grid grid-cols-2 gap-3">
                  <CardField id="full_name" label="Nom sur la carte" placeholder="Nom complet" className="col-span-2" />
                  <CardField
                    id="card-number-input"
                    label="Numéro de carte"
                    placeholder="•••• •••• •••• ••••"
                    className="col-span-2"
                  />
                  <CardField id="card-expiration-input" label="Expiration" placeholder="MM/AA" />
                  <CardField id="cvv-input" label="CVV" placeholder="•••" />
                </fieldset>

                <button
                  type="button"
                  onClick={() => {
                    setPayError(null);
                    setDialogOpen(true);
                  }}
                  disabled={isPaid}
                  className="w-full rounded-lg bg-blue-800 px-5 py-2.5 text-sm font-medium text-white hover:bg-blue-900 disabled:bg-slate-200 disabled:text-slate-500"
                >
                  {isPaid ? "Facture réglée" : "Payer (démo)"}
                </button>
              </section>
            </div>
          </div>
        </div>

        {dialogOpen && (
          <PaymentAmountDialog
            due={due}
            onConfirm={pay}
            onCancel={() => setDialogOpen(false)}
            isPaying={loading}
            error={payError}
          />
        )}
      </main>
    </div>
  );
};

export default PaymentCourse;
