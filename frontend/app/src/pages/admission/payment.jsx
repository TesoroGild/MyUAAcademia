import logo2 from "../../assets/img/UA_Logo2.jpg";
import { Navigate, useLocation, useNavigate } from "react-router-dom";
import { useState } from "react";
import PaymentForm from "../../components/payment";
import { APPLICATION_FEE, applicationTotal } from "../../utils/fees.util";

const PaymentAdmission = () => {
  const navigate = useNavigate();
  const location = useLocation();
  const userInProcess = location.state?.userInProcess;

  const titles = userInProcess?.titles ?? [];
  const AMOUNT = applicationTotal(titles.length);

  const [isLoading, setIsLoading] = useState(false);

  const pay = () => {
    setIsLoading(true);
    setTimeout(() => {
      setIsLoading(false);
      navigate("/admission/bill", { state: { userInProcess, paid: AMOUNT }, replace: true });
    }, 1500);
  };

  // Arrivée directe sans compte créé, ou sans programme : rien à payer
  if (!userInProcess || titles.length === 0) return <Navigate to="/admission" replace />;

  return (
    <div className="min-h-screen bg-slate-50">
      {/* Header */}
      <header className="bg-white border-b border-slate-200 sticky top-0 z-50">
        <div className="max-w-4xl mx-auto px-6 h-16 flex items-center gap-3">
          <img src={logo2} alt="UA Logo" className="h-8 w-auto object-contain" />
          <span className="font-semibold text-slate-800 text-sm uppercase tracking-wide hidden sm:block">
            MyUA Academia — Paiement des frais d&apos;admission
          </span>
        </div>
      </header>

      <div className="max-w-4xl mx-auto px-6 py-8">
        <div className="mb-6">
          <h1 className="text-lg font-bold text-slate-900">Frais d&apos;étude de dossier</h1>
          <p className="text-sm text-slate-500 mt-1">
            Ces frais couvrent l&apos;analyse de votre dossier d&apos;admission. Ils ne sont pas remboursables.
          </p>
        </div>

        {/* Récap étudiant */}
        <div className="bg-white border border-slate-200 rounded-xl p-5 mb-6">
          <div className="flex items-center justify-between">
            <div>
              <p className="text-sm font-semibold text-slate-900">
                {userInProcess?.firstName} {userInProcess?.lastName}
              </p>
              <p className="text-xs text-slate-500 mt-0.5">{userInProcess?.program}</p>
            </div>
            <span className="text-lg font-bold text-slate-900">{AMOUNT} $</span>
          </div>
        </div>

        <div className="grid lg:grid-cols-5 gap-6">
          {/* Formulaire paiement */}
          <div className="lg:col-span-3">
            <PaymentForm
              total={AMOUNT}
              isLoading={isLoading}
              defaultName={`${userInProcess?.firstName ?? ""} ${userInProcess?.lastName ?? ""}`.trim()}
              onPay={pay}
            />
          </div>

          {/* Récap paiement */}
          <div className="lg:col-span-2 flex flex-col gap-4">
            <div className="bg-white border border-slate-200 rounded-xl p-5">
              <p className="text-xs font-semibold text-slate-500 uppercase tracking-wide mb-4">Récapitulatif</p>
              <div className="flex flex-col gap-2 text-sm">
                {titles.map((t) => (
                  <div key={t} className="flex justify-between text-slate-600">
                    <span>Frais d&apos;étude — {t}</span>
                    <span>{APPLICATION_FEE} $</span>
                  </div>
                ))}
                <div className="flex justify-between text-slate-600">
                  <span>Taxes</span>
                  <span>0 $</span>
                </div>
                <div className="border-t border-slate-100 pt-2 mt-1 flex justify-between font-semibold text-slate-900">
                  <span>Total</span>
                  <span>{AMOUNT} $</span>
                </div>
              </div>
            </div>

            {/* Logos paiement */}
            <div className="bg-white border border-slate-200 rounded-xl p-5">
              <p className="text-xs text-slate-400 text-center mb-3">Paiements sécurisés acceptés</p>
              <div className="flex items-center justify-center gap-6">
                <img
                  className="h-6 w-auto"
                  src="https://flowbite.s3.amazonaws.com/blocks/e-commerce/brand-logos/visa.svg"
                  alt="Visa"
                />
                <img
                  className="h-6 w-auto"
                  src="https://flowbite.s3.amazonaws.com/blocks/e-commerce/brand-logos/mastercard.svg"
                  alt="Mastercard"
                />
                <img
                  className="h-6 w-auto"
                  src="https://flowbite.s3.amazonaws.com/blocks/e-commerce/brand-logos/paypal.svg"
                  alt="PayPal"
                />
              </div>
            </div>

            <p className="text-xs text-slate-400 text-center">
              En procédant au paiement, vous acceptez les conditions d&apos;admission de MyUA Academia.
            </p>
          </div>
        </div>
      </div>
    </div>
  );
};

export default PaymentAdmission;
