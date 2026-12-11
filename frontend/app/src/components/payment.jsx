import { useState } from "react";
import { HiCreditCard, HiLightningBolt } from "react-icons/hi";

const inputCls =
  "w-full border border-slate-300 rounded-lg px-3 py-2.5 text-sm text-slate-900 focus:outline-none focus:ring-2 focus:ring-blue-700 focus:border-transparent transition";
const labelCls = "text-xs font-semibold text-slate-500 uppercase tracking-wide";

const formatCard = (val) =>
  val
    .replace(/\D/g, "")
    .slice(0, 16)
    .replace(/(.{4})/g, "$1 ")
    .trim();

// Paiement simulé : aucune donnée de carte n'est envoyée ni stockée.
const PaymentForm = ({ total, defaultName = "", isLoading = false, onPay }) => {
  const [form, setForm] = useState({ fullName: "", cardNumber: "", expiry: "", cvv: "" });

  const handleChange = (e) => setForm((f) => ({ ...f, [e.target.name]: e.target.value }));
  const autofill = () =>
    setForm({ fullName: defaultName, cardNumber: "4111 1111 1111 1111", expiry: "12/28", cvv: "123" });

  const submit = (e) => {
    e.preventDefault();
    onPay();
  };

  return (
    <div className="bg-white border border-slate-200 rounded-xl overflow-hidden">
      <div className="px-6 py-4 border-b border-slate-100 bg-slate-50/50 flex items-center justify-between">
        <div className="flex items-center gap-2">
          <HiCreditCard className="w-4 h-4 text-slate-500" />
          <p className="text-sm font-semibold text-slate-900">Informations de paiement</p>
        </div>
        <button
          type="button"
          onClick={autofill}
          className="flex items-center gap-1.5 text-xs font-medium text-blue-700 bg-blue-50 border border-blue-100 hover:bg-blue-100 px-3 py-1.5 rounded-lg transition-colors"
        >
          <HiLightningBolt className="w-3.5 h-3.5" />
          Remplissage auto
        </button>
      </div>

      <form onSubmit={submit} className="p-6 flex flex-col gap-4">
        <div className="flex flex-col gap-1.5">
          <label className={labelCls}>Nom (tel qu&apos;indiqué sur la carte)</label>
          <input
            name="fullName"
            type="text"
            value={form.fullName}
            onChange={handleChange}
            required
            className={inputCls}
          />
        </div>
        <div className="flex flex-col gap-1.5">
          <label className={labelCls}>Numéro de carte</label>
          <input
            name="cardNumber"
            type="text"
            value={form.cardNumber}
            maxLength={19}
            required
            className={inputCls}
            placeholder="xxxx xxxx xxxx xxxx"
            onChange={(e) => setForm((f) => ({ ...f, cardNumber: formatCard(e.target.value) }))}
          />
        </div>
        <div className="grid grid-cols-2 gap-4">
          <div className="flex flex-col gap-1.5">
            <label className={labelCls}>Expiration</label>
            <input
              name="expiry"
              type="text"
              value={form.expiry}
              onChange={handleChange}
              placeholder="MM/AA"
              maxLength={5}
              required
              className={inputCls}
            />
          </div>
          <div className="flex flex-col gap-1.5">
            <label className={labelCls}>CVV</label>
            <input
              name="cvv"
              type="password"
              value={form.cvv}
              onChange={handleChange}
              placeholder="•••"
              maxLength={4}
              required
              className={inputCls}
            />
          </div>
        </div>
        <button
          type="submit"
          disabled={isLoading}
          className="w-full bg-blue-800 hover:bg-blue-900 disabled:opacity-50 text-white font-medium rounded-lg py-3 text-sm transition-colors mt-2"
        >
          {isLoading ? "Traitement en cours..." : `Payer ${total} $`}
        </button>
        <p className="text-xs text-slate-400 text-center">
          Paiement simulé (démo) : aucune carte réelle n&apos;est débitée.
        </p>
      </form>
    </div>
  );
};

export default PaymentForm;
