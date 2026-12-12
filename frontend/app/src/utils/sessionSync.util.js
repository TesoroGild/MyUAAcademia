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

// Retour arrière après une déconnexion : le navigateur peut ressortir la page de son cache (bfcache),
// figée telle qu'elle était, sans relancer le code ni ProtectedRoute. Elle montrerait encore les données
// de l'utilisateur parti. Si l'utilisateur affiché n'est plus celui de la session, on recharge :
// la copie en mémoire disparaît et ProtectedRoute renvoie vers la connexion.
const idOf = (user) => user?.permanentCode || user?.code || null;

export const createPageShowGuard =
  ({ getShownUser, reload }) =>
  (event) => {
    if (!event.persisted) return;

    const shown = getShownUser();
    if (!shown) return; // page publique : rien de personnel à cacher

    let stored = null;
    try {
      stored = JSON.parse(localStorage.getItem("user"));
    } catch {
      stored = null;
    }

    if (idOf(stored) !== idOf(shown)) reload();
  };
