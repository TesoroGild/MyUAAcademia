import { HiSearch, HiX } from "react-icons/hi";

// Champ de recherche avec bouton d'effacement
const SearchInput = ({ value, onChange, placeholder = "Rechercher", className = "w-72" }) => (
  <div className={`relative ${className}`}>
    <HiSearch className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" aria-hidden="true" />
    <input
      type="search"
      value={value}
      onChange={(e) => onChange(e.target.value)}
      placeholder={placeholder}
      aria-label={placeholder}
      className="border border-slate-200 rounded-lg pl-9 pr-8 py-2 text-sm w-full bg-white focus:outline-none focus:ring-2 focus:ring-blue-700"
    />
    {value && (
      <button
        type="button"
        onClick={() => onChange("")}
        aria-label="Effacer la recherche"
        className="absolute right-2 top-1/2 -translate-y-1/2 p-1 text-slate-400 hover:text-slate-600"
      >
        <HiX className="w-3.5 h-3.5" />
      </button>
    )}
  </div>
);

export default SearchInput;
