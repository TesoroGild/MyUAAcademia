// Date de naissance : mêmes règles que le back (création et modification)
// Pas de date dans le futur ; âge révolu de 16 à 100 ans pour un étudiant, de 18 à 100 ans pour un employé
export const AGE_LIMITS = {
  student:  { min: 16, max: 100 },
  employee: { min: 18, max: 100 },
};

// "2001-04-17" <-> Date locale, sans décalage de fuseau (new Date("2001-04-17") serait lu en UTC)
export const fromIsoDate = (iso) => (iso ? new Date(`${iso}T00:00:00`) : null);
export const toIsoDate = (date) => (date ? date.toLocaleDateString("en-CA") : "");

const startOfDay = (d) => new Date(d.getFullYear(), d.getMonth(), d.getDate());

// Âge révolu à une date donnée
export const ageOn = (birth, today = new Date()) => {
  let age = today.getFullYear() - birth.getFullYear();
  const birthdayThisYear = new Date(today.getFullYear(), birth.getMonth(), birth.getDate());
  if (startOfDay(today) < birthdayThisYear) age -= 1;
  return age;
};

// Bornes du calendrier : du plus âgé autorisé (veille de ses max + 1 ans) au plus jeune (min ans aujourd'hui)
export const birthDateBounds = (kind, today = new Date()) => {
  const { min, max } = AGE_LIMITS[kind];
  const t = startOfDay(today);
  return {
    minDate: new Date(t.getFullYear() - max - 1, t.getMonth(), t.getDate() + 1),
    maxDate: new Date(t.getFullYear() - min, t.getMonth(), t.getDate()),
  };
};

// Pour react-hook-form : true si valide, sinon le message à afficher (le « requis » est géré à part)
export const validateBirthDate = (iso, kind, today = new Date()) => {
  if (!iso) return true;
  const birth = fromIsoDate(iso);
  if (Number.isNaN(birth.getTime())) return "Date de naissance invalide.";
  if (birth > startOfDay(today)) return "La date de naissance ne peut pas être dans le futur.";
  const { min, max } = AGE_LIMITS[kind];
  const age = ageOn(birth, today);
  if (age < min) return `L'âge minimum est de ${min} ans.`;
  if (age > max) return `L'âge maximum est de ${max} ans.`;
  return true;
};
