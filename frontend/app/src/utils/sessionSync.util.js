// Synchronise la session entre onglets : localStorage est partagé, et l'événement « storage »
// n'est envoyé qu'aux AUTRES onglets. Une déconnexion dans l'onglet A vide le localStorage :
// l'onglet B doit oublier l'utilisateur, sinon il reste ouvert et chaque action échoue.
export const createStorageSync =
  ({ onLogout, onLogin }) =>
  (event) => {
    // key === null : localStorage.clear() (déconnexion) ; on ignore les autres clés
    if (event.key !== null && event.key !== "user") return;

    const stored = localStorage.getItem("user");
    if (!stored) return onLogout();

    try {
      onLogin(JSON.parse(stored));
    } catch {
      onLogout();
    }
  };
