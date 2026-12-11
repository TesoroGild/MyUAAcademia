import axios from "axios";

// Pas de redirection pour un visiteur non connecté ni pour les appels de connexion
const isLoginCall = (url = "") => url.toLowerCase().includes("login");

const isSessionCheck = (url = "") => url.includes("/Auth/reconnect");

export const createErrorHandler =
  ({ assign = (path) => window.location.assign(path), getPathname = () => window.location.pathname } = {}) =>
  (error) => {
    const status = error.response?.status;
    const url = error.config?.url;
    const code = error.response?.data?.code;

    // Session expirée : on nettoie et on renvoie vers la bonne page de connexion
    if (
      status === 401 &&
      localStorage.getItem("user") &&
      !isLoginCall(url) &&
      !isSessionCheck(url) &&
      !getPathname().startsWith("/login")
    ) {
      const target = localStorage.getItem("userRole")?.toLowerCase() === "student" ? "/login/user" : "/login/employee";
      localStorage.clear();
      assign(target);
      return Promise.reject(error);
    }

    // Étudiant dont la phase ne donne pas accès à cette page : on teste `code`, jamais `message`
    if (status === 403 && code === "PHASE_NOT_ACTIVE" && !getPathname().startsWith("/applications")) {
      assign("/applications");
    }

    // Compte démo : bannière affichée par App.jsx
    if (status === 403 && code === "DEMO_ACCOUNT") {
      window.dispatchEvent(new CustomEvent("demo-blocked"));
    }

    // Les autres erreurs (FORBIDDEN_ROLE, NOT_OWNER, 429...) sont gérées par le composant appelant
    return Promise.reject(error);
  };

axios.interceptors.response.use((response) => response, createErrorHandler());
