import { useEffect, useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import { Toast, ToastToggle } from "flowbite-react";
import { HiExclamation, HiEye, HiEyeOff, HiX } from "react-icons/hi";
import { demoLoginS, employeeLogin, userLogin } from "../../services/auth.service";
import { ADMIN_ROLES } from "../../utils/roles.util";
import { takeSessionEndMessage } from "../../utils/sessionEnd.util";
import uaLogo from "../../assets/img/UA_Logo2.jpg";
import { Avatar } from "flowbite-react";

const PROFILES = {
  employee: {
    title: "Espace Employé",
    subtitle: "Connectez-vous avec votre code employé.",
    codeLabel: "Code employé",
    codePlaceholder: "ex. ABCD12345678",
    codeHint: "Votre code vous a été fourni par l'administration.",
    loginFn: employeeLogin,
    roleRedirects: {
      default: "/professorspace",
    },
    // Position des floaters (grand écran) : coins autour de la carte
    demo: [
      { role: "admin", label: "Administrateur", pos: "-left-52 top-6", dur: "6s", delay: "0s" },
      { role: "director", label: "Directeur", pos: "-left-52 bottom-6", dur: "7s", delay: "1.2s" },
      { role: "secretary", label: "Secrétaire", pos: "-right-52 top-6", dur: "6.5s", delay: "0.6s" },
      { role: "professor", label: "Professeur", pos: "-right-52 bottom-6", dur: "7.5s", delay: "1.8s" },
    ],
  },
  student: {
    title: "Espace Étudiant",
    subtitle: "Connectez-vous avec votre matricule étudiant.",
    codeLabel: "Matricule",
    codePlaceholder: "ex. STU20240001",
    codeHint: "Votre matricule figure sur votre carte étudiante.",
    loginFn: userLogin,
    roleRedirects: {
      default: "/studentspace",
    },
    demo: [{ role: "student", label: "Étudiant" }],
  },
};

// Carte de connexion démo : aucun identifiant côté front, seulement un rôle
const DemoButton = ({ item, onPick, disabled, floating }) => (
  <button
    type="button"
    disabled={disabled}
    onClick={() => onPick(item.role)}
    style={floating ? { animationDuration: item.dur, animationDelay: item.delay } : undefined}
    className={
      floating
        ? `demo-float hidden lg:flex absolute ${item.pos} w-44 flex-col items-start gap-0.5 bg-white/90 backdrop-blur border border-slate-200 rounded-xl px-4 py-3 text-left shadow-lg shadow-slate-200/70 hover:-translate-y-1 hover:border-blue-700 hover:shadow-xl transition disabled:opacity-50`
        : "flex items-center justify-between w-full text-left text-sm text-slate-600 hover:text-blue-800 border border-slate-200 rounded-lg px-3 py-2 disabled:opacity-50 transition-colors"
    }
  >
    <span className={floating ? "text-sm font-semibold text-slate-900" : ""}>{item.label}</span>
    <span className="text-xs text-blue-700">Connexion démo →</span>
  </button>
);

function Login({ type, onLogin }) {
  const config = PROFILES[type];
  const navigate = useNavigate();
  const location = useLocation();

  const [form, setForm] = useState({ code: location.state?.code ?? "", pwd: "" });
  const [codeFocused, setCodeFocused] = useState(false);
  const [pwdFocused, setPwdFocused] = useState(false);
  const [errorToast, setErrorToast] = useState({ show: false, message: "" });
  const [warnToast, setWarnToast] = useState(false);
  const [loading, setLoading] = useState(false);
  const [showPwd, setShowPwd] = useState(false);

  // Session coupée par le back (compte suspendu, plus de contrat) : on explique pourquoi on est ici
  useEffect(() => {
    const message = takeSessionEndMessage();
    if (!message) return;
    setErrorToast({ show: true, message });
    setTimeout(() => setErrorToast({ show: false, message: "" }), 8000);
  }, []);

  const showError = (msg) => {
    setErrorToast({ show: true, message: msg });
    setTimeout(() => setErrorToast({ show: false, message: "" }), 5000);
  };

  // Suite commune à la connexion normale et à la connexion démo
  const finishLogin = (result) => {
    onLogin(result.userConnected);
    const role = result.userConnected.userRole.toLowerCase();
    const redirect = ADMIN_ROLES.includes(role) ? "/adminspace" : config.roleRedirects.default;
    const from = location.state?.from?.pathname || redirect;
    navigate(from, { replace: true });
  };

  const attempt = async (call) => {
    setLoading(true);
    try {
      const result = await call();
      if (result.success) finishLogin(result);
      else showError(result.message);
    } catch (e) {
      console.error(e);
      const status = e.response?.status;
      if (status === 429) showError("Trop de tentatives. Réessayez dans un instant.");
      else if (status === 404) showError("La démonstration est désactivée.");
      else if (status === 400) showError("Compte de démonstration inconnu.");
      else {
        setWarnToast(true);
        setTimeout(() => setWarnToast(false), 5000);
      }
    } finally {
      setLoading(false);
    }
  };

  const handleSubmit = (e) => {
    e.preventDefault();
    const payload =
      type === "student" ? { permanentCode: form.code, pwd: form.pwd } : { code: form.code, pwd: form.pwd };
    attempt(() => config.loginFn(payload));
  };

  const handleDemo = (role) => attempt(() => demoLoginS(role));

  const handleForgotPassword = () => {
    // On passe le type actuel dans l'URL pour la page suivante
    // Si type est "user", on peut le transformer en "student" si tu préfères ce mot
    const roleParam = type === "student" ? "student" : "employee";
    navigate(`/resetpwd?role=${roleParam}`);
  };

  return (
    <div className="min-h-screen bg-slate-50 flex items-center justify-center px-4">
      {/* Toasts */}
      <div className="fixed top-4 right-4 z-50 flex flex-col gap-2">
        {warnToast && (
          <Toast>
            <div className="inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-orange-100 text-orange-500">
              <HiExclamation className="h-5 w-5" />
            </div>
            <div className="ml-3 text-sm font-normal">Impossible de contacter le serveur. Veuillez réessayer.</div>
            <ToastToggle />
          </Toast>
        )}
        {errorToast.show && (
          <Toast>
            <div className="inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-red-100 text-red-500">
              <HiX className="h-5 w-5" />
            </div>
            <div className="ml-3 text-sm font-normal">{errorToast.message}</div>
            <ToastToggle />
          </Toast>
        )}
      </div>

      <div className="relative w-full max-w-md">
        {/* Floaters démo (grand écran, employés) */}
        {type === "employee" &&
          config.demo.map((d) => <DemoButton key={d.role} item={d} onPick={handleDemo} disabled={loading} floating />)}

        {/* Card */}
        <div className="w-full bg-white border border-slate-200 rounded-2xl shadow-sm p-8">
          {/* Header */}
          <div className="mb-8">
            <div className="flex items-center gap-3">
              <Avatar img={uaLogo} bordered size="sm" />
              <span className="font-semibold text-slate-800 text-sm tracking-wide uppercase">MyUA Academia</span>
            </div>
            <h1 className="text-xl font-bold text-slate-900">{config.title}</h1>
            <p className="text-sm text-slate-500 mt-1">{config.subtitle}</p>
          </div>

          {/* Form */}
          <form onSubmit={handleSubmit} className="flex flex-col gap-5">
            {/* Code */}
            <div className="flex flex-col gap-1.5">
              <label htmlFor="code" className="text-sm font-medium text-slate-700">
                {config.codeLabel}
              </label>
              <input
                type="text"
                id="code"
                name="code"
                placeholder={config.codePlaceholder}
                value={form.code}
                onChange={(e) => setForm({ ...form, code: e.target.value })}
                onBlur={() => setCodeFocused(true)}
                required
                className="border border-slate-300 rounded-lg px-3 py-2.5 text-sm text-slate-900 placeholder-slate-400 focus:outline-none focus:ring-2 focus:ring-blue-700 focus:border-transparent transition"
              />
              {codeFocused && !form.code && <span className="text-xs text-red-500">Ce champ est requis.</span>}
              <span className="text-xs text-slate-400">{config.codeHint}</span>
            </div>

            {/* Mot de passe */}
            <div className="flex flex-col gap-1.5">
              <label htmlFor="pwd" className="text-sm font-medium text-slate-700">
                Mot de passe
              </label>
              <div className="relative">
                <input
                  type={showPwd ? "text" : "password"}
                  id="pwd"
                  name="pwd"
                  placeholder="••••••••"
                  value={form.pwd}
                  onChange={(e) => setForm({ ...form, pwd: e.target.value })}
                  onBlur={() => setPwdFocused(true)}
                  required
                  className="w-full border border-slate-300 rounded-lg px-3 py-2.5 pr-10 text-sm text-slate-900 placeholder-slate-400 focus:outline-none focus:ring-2 focus:ring-blue-700 focus:border-transparent transition"
                />
                <button
                  type="button"
                  onClick={() => setShowPwd(!showPwd)}
                  className="absolute right-3 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-700 transition-colors"
                >
                  {showPwd ? <HiEyeOff className="w-4 h-4" /> : <HiEye className="w-4 h-4" />}
                </button>
              </div>
              {pwdFocused && !form.pwd && (
                <span className="text-xs text-red-500">Veuillez saisir votre mot de passe.</span>
              )}
            </div>

            {/* Submit */}
            <button
              type="submit"
              disabled={!form.code || !form.pwd || loading}
              className="w-full bg-blue-800 hover:bg-blue-900 disabled:opacity-50 disabled:cursor-not-allowed text-white font-medium rounded-lg py-2.5 text-sm transition-colors flex items-center justify-center gap-2"
            >
              {loading ? (
                <>
                  <svg className="animate-spin w-4 h-4" viewBox="0 0 24 24" fill="none">
                    <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                    <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8v8z" />
                  </svg>
                  Connexion...
                </>
              ) : (
                "Se connecter"
              )}
            </button>
          </form>

          {/* Comptes démo : étudiant toujours ici ; employés seulement sous lg (sinon floaters) */}
          <div className={`mt-6 flex flex-col gap-2 ${type === "employee" ? "lg:hidden" : ""}`}>
            <p className="text-xs font-semibold text-slate-500 uppercase tracking-wide">Compte de démonstration</p>
            {config.demo.map((d) => (
              <DemoButton key={d.role} item={d} onPick={handleDemo} disabled={loading} />
            ))}
          </div>

          {/* Back */}
          <button
            onClick={handleForgotPassword}
            className="mt-4 text-xs text-slate-400 hover:text-slate-600 transition-colors"
          >
            Mot de passe oublié ?
          </button>
          <button
            onClick={() => navigate("/")}
            className="mt-6 w-full text-center text-xs text-slate-400 hover:text-slate-600 transition-colors"
          >
            ← Retour à l&apos;accueil
          </button>
        </div>
      </div>
    </div>
  );
}

export default Login;
