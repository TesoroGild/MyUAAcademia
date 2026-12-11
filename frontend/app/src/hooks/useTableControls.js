import { useMemo, useState } from "react";

// Comparaison « naturelle » en français : accents, majuscules et nombres dans le texte (INF2 avant INF10)
const collator = new Intl.Collator("fr", { sensitivity: "base", numeric: true });

const normalize = (v) =>
  String(v ?? "")
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "")
    .toLowerCase();

// Les valeurs vides vont toujours à la fin, quel que soit le sens du tri
export const compareValues = (a, b) => {
  const emptyA = a === null || a === undefined || a === "";
  const emptyB = b === null || b === undefined || b === "";
  if (emptyA || emptyB) return emptyA === emptyB ? 0 : emptyA ? 1 : -1;
  const na = Number(a),
    nb = Number(b);
  if (!Number.isNaN(na) && !Number.isNaN(nb)) return na - nb;
  return collator.compare(String(a), String(b));
};

// Recherche, tri et pagination d'une liste déjà chargée (côté front)
//   rows        : les lignes, déjà filtrées par les filtres propres à la page.
//                 À mémoriser (useMemo) dans la page : une nouvelle liste ramène à la page 1
//   searchKeys  : champs lus par la recherche (sans accents ni casse)
//   sortValues  : { clé de tri : (ligne) => valeur } ; une clé absente lit ligne[clé]
//   initialSort : { key, dir: "asc" | "desc" }
export const useTableControls = (
  rows,
  { searchKeys = [], sortValues = {}, initialSort = null, pageSize: initialPageSize = 25 } = {},
) => {
  const [query, setQueryState] = useState("");
  const [sort, setSortState] = useState(initialSort);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSizeState] = useState(initialPageSize);
  const [prevRows, setPrevRows] = useState(rows);

  // Une recherche, un tri, un filtre ou un changement de taille ramènent à la première page.
  // Le retour à la page 1 se fait au moment du changement, pas dans un useEffect : un effet passe
  // après l'affichage et pouvait annuler un clic sur « Page suivante » fait juste après le chargement.
  if (rows !== prevRows) {
    setPrevRows(rows);
    setPage(1);
  }
  const setQuery = (q) => {
    setQueryState(q);
    setPage(1);
  };
  const setSort = (s) => {
    setSortState(s);
    setPage(1);
  };
  const setPageSize = (n) => {
    setPageSizeState(n);
    setPage(1);
  };

  const filtered = useMemo(() => {
    const q = normalize(query.trim());
    if (!q) return rows;
    return rows.filter((row) => searchKeys.some((k) => normalize(row[k]).includes(q)));
  }, [rows, query, searchKeys]);

  const sorted = useMemo(() => {
    if (!sort) return filtered;
    const read = sortValues[sort.key] ?? ((row) => row[sort.key]);
    const factor = sort.dir === "desc" ? -1 : 1;
    return [...filtered].sort((a, b) => {
      const va = read(a),
        vb = read(b);
      const emptyA = va === null || va === undefined || va === "";
      const emptyB = vb === null || vb === undefined || vb === "";
      if (emptyA || emptyB) return compareValues(va, vb); // vides à la fin, même en décroissant
      return factor * compareValues(va, vb);
    });
  }, [filtered, sort, sortValues]);

  const pageCount = Math.max(1, Math.ceil(sorted.length / pageSize));

  const currentPage = Math.min(page, pageCount);
  const pageRows = sorted.slice((currentPage - 1) * pageSize, currentPage * pageSize);

  // 1er clic : croissant ; 2e : décroissant ; 3e : retour à l'ordre d'origine
  const toggleSort = (key) =>
    setSort((s) => {
      if (!s || s.key !== key) return { key, dir: "asc" };
      if (s.dir === "asc") return { key, dir: "desc" };
      return null;
    });

  return {
    query,
    setQuery,
    sort,
    setSort,
    toggleSort,
    page: currentPage,
    setPage,
    pageSize,
    setPageSize,
    pageCount,
    total: sorted.length,
    pageRows,
  };
};
