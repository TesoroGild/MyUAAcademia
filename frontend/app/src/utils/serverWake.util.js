// Réveil du serveur gratuit (Render + Neon) au chargement de l'app.
// États envoyés à onState :
//   "checking" : premier appel en cours, rien à afficher (sur AWS, la réponse arrive avant 3 s) ;
//   "waking"   : pas de réponse après 3 s, ou réponse 503 / 429 / erreur réseau : on attend et on réessaie ;
//   "up"       : 200, le bandeau disparaît ;
//   "down"     : toujours rien après 90 s, on arrête et on affiche une erreur (avec « Réessayer »).
export const SLOW_AFTER_MS = 3000;
export const RETRY_EVERY_MS = 5000;
export const GIVE_UP_AFTER_MS = 90000;

export const startServerWake = ({ check, onState }) => {
  let stopped = false;
  let state = "checking";
  const startedAt = Date.now();
  const timers = new Set();

  const later = (fn, ms) => {
    const id = setTimeout(() => {
      timers.delete(id);
      fn();
    }, ms);
    timers.add(id);
  };
  const stop = () => {
    stopped = true;
    timers.forEach(clearTimeout);
    timers.clear();
  };
  const setState = (next, detail) => {
    state = next;
    onState(next, detail);
  };

  const attempt = async () => {
    const res = await check();
    if (stopped) return;
    if (res?.success) {
      stop();
      return setState("up");
    }
    if (Date.now() - startedAt + RETRY_EVERY_MS > GIVE_UP_AFTER_MS) {
      stop();
      // Message du back seulement s'il vient de lui (503) ; sinon (réseau), le texte par défaut du bandeau
      return setState("down", res?.status ? res.message : undefined);
    }
    if (state === "checking") setState("waking");
    later(attempt, RETRY_EVERY_MS);
  };

  onState("checking");
  later(() => state === "checking" && setState("waking"), SLOW_AFTER_MS);
  attempt();
  return stop;
};
