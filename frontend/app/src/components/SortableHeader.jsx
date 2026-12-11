import { HiChevronUp, HiChevronDown, HiSelector } from "react-icons/hi";

// En-tête de colonne triable : un clic trie (croissant, décroissant, puis ordre d'origine)
const SortableHeader = ({ label, sortKey, sort, onSort, className = "" }) => {
  const active = sort?.key === sortKey;
  const Icon = !active ? HiSelector : sort.dir === "asc" ? HiChevronUp : HiChevronDown;
  return (
    <th
      aria-sort={active ? (sort.dir === "asc" ? "ascending" : "descending") : "none"}
      className={`text-left py-3 px-4 text-xs text-slate-400 font-medium uppercase tracking-wide whitespace-nowrap ${className}`}
    >
      <button
        type="button"
        onClick={() => onSort(sortKey)}
        className={`inline-flex items-center gap-1 uppercase tracking-wide hover:text-slate-700 ${active ? "text-slate-700" : ""}`}
      >
        {label}
        <Icon className={`w-3.5 h-3.5 ${active ? "" : "opacity-40"}`} aria-hidden="true" />
      </button>
    </th>
  );
};

export default SortableHeader;
