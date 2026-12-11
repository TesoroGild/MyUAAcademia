// Session coupée par le back à la reconnexion (compte suspendu, plus de contrat en cours) :
// c'est une déconnexion, avec un message à montrer sur la page de connexion
export const SESSION_END_CODES = ["ACCOUNT_SUSPENDED", "NO_ACTIVE_CONTRACT"];

const KEY = "sessionEndMessage";

export const loginPathFor = (role) => (role?.toLowerCase() === "student" ? "/login/user" : "/login/employee");

// sessionStorage : survit à la redirection, reste propre à l'onglet
export const rememberSessionEnd = (message) => {
  try {
    sessionStorage.setItem(KEY, message);
  } catch {
    /* stockage indisponible : pas de message */
  }
};

// Lu une seule fois par la page de connexion
export const takeSessionEndMessage = () => {
  try {
    const message = sessionStorage.getItem(KEY);
    sessionStorage.removeItem(KEY);
    return message;
  } catch {
    return null;
  }
};

// Reconnexion refusée : on oublie l'utilisateur. Si le back a coupé la session (suspension, contrat),
// on garde son message et on renvoie la page de connexion où aller (null sinon).
// Pas de rechargement complet : il effacerait le message déjà lu par la page de connexion
export const handleRejectedSessionCheck = (response, pathname = window.location.pathname) => {
  const role = localStorage.getItem("userRole");
  localStorage.clear();
  if (!SESSION_END_CODES.includes(response?.code)) return null;
  rememberSessionEnd(response.message);
  return pathname.startsWith("/login") ? null : loginPathFor(role);
};
