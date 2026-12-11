import { formatPhoneNumberIntl, parsePhoneNumber } from "react-phone-number-input";

// Affichage lisible : "+1 514 555 0123". Une ancienne valeur non E.164 s'affiche telle quelle.
export const displayPhone = (raw) => (raw ? formatPhoneNumberIntl(raw) || raw : "");

export const toE164 = (raw, country = "CA") => {
  if (!raw) return undefined;
  try {
    return parsePhoneNumber(raw, country)?.number;
  } catch {
    return undefined;
  }
};
