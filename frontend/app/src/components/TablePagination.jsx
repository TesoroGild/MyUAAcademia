import { HiChevronLeft, HiChevronRight } from "react-icons/hi";

const SIZES = [25, 50, 100];

// Pied de tableau : « 1 à 25 sur 340 », taille de page, page précédente / suivante
const TablePagination = ({ page, pageCount, pageSize, total, onPage, onPageSize, label = "ligne(s)" }) => {
  if (total === 0) return null;
  const from = (page - 1) * pageSize + 1;
  const to = Math.min(page * pageSize, total);
  const btn =
    "p-1.5 rounded-lg border border-slate-200 text-slate-500 hover:border-slate-300 disabled:opacity-40 disabled:cursor-not-allowed";
  return (
    <div className="flex flex-wrap items-center justify-between gap-3 px-4 py-3 border-t border-slate-100 text-xs text-slate-500">
      <span>
        {from} à {to} sur {total} {label}
      </span>
      <div className="flex items-center gap-3">
        <label className="flex items-center gap-1.5">
          Par page
          <select
            aria-label="Lignes par page"
            value={pageSize}
            onChange={(e) => onPageSize(Number(e.target.value))}
            className="border border-slate-200 rounded-md px-1.5 py-1 bg-white text-slate-700"
          >
            {SIZES.map((s) => (
              <option key={s} value={s}>
                {s}
              </option>
            ))}
          </select>
        </label>
        <span>
          Page {page} / {pageCount}
        </span>
        <button
          type="button"
          className={btn}
          onClick={() => onPage(page - 1)}
          disabled={page <= 1}
          aria-label="Page précédente"
        >
          <HiChevronLeft className="w-4 h-4" />
        </button>
        <button
          type="button"
          className={btn}
          onClick={() => onPage(page + 1)}
          disabled={page >= pageCount}
          aria-label="Page suivante"
        >
          <HiChevronRight className="w-4 h-4" />
        </button>
      </div>
    </div>
  );
};

export default TablePagination;
