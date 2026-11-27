import axios from "axios";

const isLoginPage = () => window.location.pathname.startsWith("/login");

// Pas de redirection pour un visiteur non connecté ni pour les appels de connexion
const isLoginCall = (url = "") => url.toLowerCase().includes("login");

axios.interceptors.response.use(
  (response) => response,
  (error) => {
    const status = error.response?.status;
    const url = error.config?.url;

    // Session expirée : on nettoie et on renvoie vers la bonne page de connexion
    if (status === 401 && localStorage.getItem("user") && !isLoginCall(url) && !isLoginPage()) {
      const target = localStorage.getItem("userRole")?.toLowerCase() === "student" ? "/login/user" : "/login/employee";
      localStorage.clear();
      window.location.assign(target);
      return Promise.reject(error);
    }

    // Étudiant dont la phase ne donne pas accès à cette page : on teste `code`, jamais `message`
    if (status === 403 && error.response?.data?.code === "PHASE_NOT_ACTIVE" && !window.location.pathname.startsWith("/applications")) {
      window.location.assign("/applications");
    }

    if (status === 403 && error.response?.data?.code === "DEMO_ACCOUNT") {
      window.dispatchEvent(new CustomEvent("demo-blocked"));
    }
    // Les autres 403 (DEMO_ACCOUNT, FORBIDDEN_ROLE, NOT_OWNER) sont gérés par le composant appelant
    return Promise.reject(error);
  }
);
