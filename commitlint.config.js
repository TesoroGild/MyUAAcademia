// Conventional Commits, comme décidé pour le projet (front et back) :
// type(portée): description, à l'impératif, en minuscules, sans point final.
// Portées libres (web/students, api/auth…). Les commits de merge sont ignorés.
module.exports = {
  extends: ["@commitlint/config-conventional"],
  rules: {
    "header-max-length": [2, "always", 72],
    // Le corps s'écrit en paragraphes : pas de retour à la ligne imposé
    "body-max-line-length": [0],
    "footer-max-line-length": [0],
  },
};
