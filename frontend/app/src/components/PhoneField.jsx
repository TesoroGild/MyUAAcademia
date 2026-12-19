import PhoneInput from "react-phone-number-input";
import flags from "react-phone-number-input/flags";
import "react-phone-number-input/style.css";

// Champ téléphone commun : toujours en format international (« +1 514 555 0123 »), le Canada par défaut.
// On efface « +1 » pour taper un autre indicatif (« +33 6 12 34 56 78 »), ou on choisit le pays dans la liste.
// Les drapeaux viennent du paquet (pas d'un site externe, que la CSP de CloudFront peut bloquer).
const PhoneField = ({ value, onChange, inputClassName, id, ...rest }) => (
  <PhoneInput
    id={id}
    flags={flags}
    defaultCountry="CA"
    international
    value={value || undefined}
    onChange={onChange}
    numberInputProps={{ className: inputClassName }}
    {...rest}
  />
);

export default PhoneField;
