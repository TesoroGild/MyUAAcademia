import { useState } from "react";
import { parsePaymentAmount } from "../../utils/paymentAmount.util";

// Étape « banque » simulée : l'étudiant choisit combien il paie (au plus le solde dû), puis confirme.
// Aucune donnée de carte n'est demandée.
const PaymentAmountDialog = ({ due, onConfirm, onCancel, isPaying, error }) => {
  const [text, setText] = useState("");
  const [touched, setTouched] = useState(false);
  const { value, error: amountError } = parsePaymentAmount(text, due);

  const submit = (e) => {
    e.preventDefault();
    setTouched(true);
    if (value !== null) onConfirm(value);
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4">
      <form
        role="dialog"
        aria-modal="true"
        aria-labelledby="payment-dialog-title"
        onSubmit={submit}
        className="w-full max-w-sm rounded-xl bg-white p-6 shadow-xl flex flex-col gap-4"
      >
        <div>
          <h3 id="payment-dialog-title" className="text-base font-semibold text-slate-900">
            Combien voulez-vous payer ?
          </h3>
          <p className="text-xs text-slate-500 mt-1">Paiement de démonstration : aucune carte n&apos;est débitée.</p>
        </div>

        <p className="text-sm text-slate-700">
          Solde dû : <span className="font-semibold">{due.toFixed(2)} $</span>
        </p>

        <div>
          <label htmlFor="payment-amount" className="mb-1 block text-sm font-medium text-slate-700">
            Montant ($)
          </label>
          <input
            id="payment-amount"
            type="text"
            inputMode="decimal"
            autoFocus
            value={text}
            onChange={(e) => setText(e.target.value)}
            onBlur={() => setTouched(true)}
            aria-invalid={touched && amountError ? "true" : "false"}
            aria-describedby="payment-amount-error"
            placeholder="ex. 250,50"
            className="block w-full rounded-lg border border-slate-300 p-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-blue-700"
          />
          <p id="payment-amount-error" className="mt-1 min-h-4 text-xs text-red-600">
            {touched ? amountError : ""}
          </p>
        </div>

        {error && (
          <p role="alert" className="rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
            {error}
          </p>
        )}

        <div className="flex justify-end gap-2">
          <button
            type="button"
            onClick={onCancel}
            disabled={isPaying}
            className="rounded-lg border border-slate-200 px-4 py-2 text-sm text-slate-600 hover:bg-slate-50"
          >
            Annuler
          </button>
          <button
            type="submit"
            disabled={value === null || isPaying}
            className="rounded-lg bg-blue-800 px-4 py-2 text-sm font-medium text-white hover:bg-blue-900 disabled:opacity-50"
          >
            {isPaying ? "Paiement en cours…" : "Confirmer le paiement"}
          </button>
        </div>
      </form>
    </div>
  );
};

export default PaymentAmountDialog;
