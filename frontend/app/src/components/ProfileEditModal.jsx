import DatePickerModule from "react-datepicker";
// Selon l'environnement (Vite ou Vitest), le module arrive avec ou sans .default
const DatePicker = DatePickerModule.default ?? DatePickerModule;
import { fr } from "date-fns/locale";
import PhoneInput from "react-phone-number-input";
import "react-phone-number-input/style.css";
import "react-datepicker/dist/react-datepicker.css";
import { birthDateBounds, fromIsoDate, toIsoDate } from "../utils/birthDate.util";

const inputCls =
  "border border-slate-300 rounded-lg px-3 py-2.5 text-sm w-full focus:outline-none focus:ring-2 focus:ring-blue-700 focus:border-transparent transition bg-white";

// Un champ du formulaire selon son type
const FieldInput = ({ field, value, onChange, ageKind }) => {
  const { id, type = "text", options, required, placeholder } = field;
  const set = (v) => onChange(id, v);

  switch (type) {
    case "phone":
      return (
        <PhoneInput
          id={id}
          defaultCountry="CA"
          value={value || undefined}
          onChange={(v) => set(v ?? "")}
          numberInputProps={{ className: inputCls }}
        />
      );
    case "date":
      return (
        <DatePicker
          id={id}
          locale={fr}
          dateFormat="dd/MM/yyyy"
          placeholderText="jj/mm/aaaa"
          selected={fromIsoDate(value)}
          onChange={(d) => set(toIsoDate(d))}
          showYearDropdown
          scrollableYearDropdown
          yearDropdownItemNumber={100}
          {...birthDateBounds(ageKind)}
          required={required}
          className={inputCls}
          popperPlacement="bottom-start"
          popperProps={{ strategy: "fixed" }}
        />
      );
    case "select":
      return (
        <select
          id={id}
          value={value ?? ""}
          onChange={(e) => set(e.target.value)}
          required={required}
          className={inputCls}
        >
          <option value="">Sélectionner</option>
          {options.map((o) => (
            <option key={o.value} value={o.value}>
              {o.label}
            </option>
          ))}
        </select>
      );
    case "nas":
      return (
        <input
          id={id}
          type="text"
          inputMode="numeric"
          maxLength={9}
          value={value ?? ""}
          placeholder={placeholder}
          onChange={(e) => set(e.target.value.replace(/\D/g, ""))}
          className={inputCls}
        />
      );
    default:
      return (
        <input
          id={id}
          type={type}
          value={value ?? ""}
          placeholder={placeholder}
          required={required}
          onChange={(e) => set(e.target.value)}
          className={inputCls}
        />
      );
  }
};

// Fenêtre de modification d'un profil, découpée en sections (Coordonnées, Identité, Mot de passe...)
// sections : [{ title, hint?, fields: [{ id, label, type?, options?, required?, placeholder?, hint? }] }]
const ProfileEditModal = ({
  open,
  onClose,
  sections,
  form,
  onChange,
  onSubmit,
  error,
  isSaving,
  ageKind = "student",
}) => {
  if (!open) return null;
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 backdrop-blur-sm" onClick={onClose}>
      <div
        className="bg-white rounded-2xl shadow-xl p-8 w-full max-w-2xl mx-4 max-h-[90vh] overflow-y-auto"
        onClick={(e) => e.stopPropagation()}
      >
        <h2 className="text-lg font-semibold text-slate-900 mb-6">Modifier le profil</h2>
        <form onSubmit={onSubmit} className="flex flex-col gap-6">
          {sections.map((section) => (
            <fieldset key={section.title} className="flex flex-col gap-3">
              <legend className="text-xs font-semibold text-slate-400 uppercase tracking-widest mb-1">
                {section.title}
              </legend>
              {section.hint && <p className="text-xs text-slate-500 -mt-1">{section.hint}</p>}
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                {section.fields.map((field) => (
                  <div key={field.id} className="flex flex-col gap-1.5">
                    <label htmlFor={field.id} className="text-sm font-medium text-slate-700">
                      {field.label}
                      {field.required && <span className="text-red-500"> *</span>}
                    </label>
                    <FieldInput field={field} value={form[field.id]} onChange={onChange} ageKind={ageKind} />
                    {field.hint && <span className="text-xs text-slate-400">{field.hint}</span>}
                  </div>
                ))}
              </div>
            </fieldset>
          ))}

          {error && (
            <p role="alert" className="text-xs text-red-600 bg-red-50 border border-red-100 rounded-lg px-3 py-2">
              {error}
            </p>
          )}

          <button
            type="submit"
            disabled={isSaving}
            className="w-full bg-blue-800 hover:bg-blue-900 disabled:opacity-50 text-white font-medium rounded-lg py-2.5 text-sm transition-colors"
          >
            {isSaving ? "Enregistrement..." : "Enregistrer les modifications"}
          </button>
        </form>
        <button
          onClick={onClose}
          className="mt-4 w-full text-center text-xs text-slate-400 hover:text-slate-600 transition-colors"
        >
          Annuler
        </button>
      </div>
    </div>
  );
};

export default ProfileEditModal;
