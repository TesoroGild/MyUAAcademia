import { describe, it, expect } from "vitest";
import { renderHook, act } from "@testing-library/react";
import { useTableControls, compareValues } from "./useTableControls";

const ROWS = Array.from({ length: 60 }, (_, i) => ({
  code: `INF${i + 1}`,
  name: i % 2 ? "Économie" : "Algèbre",
  credits: (i % 4) + 1,
}));
const KEYS = ["code", "name"];

describe("compareValues", () => {
  it("compare les nombres comme des nombres et le texte « naturellement » (INF2 avant INF10)", () => {
    expect(compareValues(2, 10)).toBeLessThan(0);
    expect(compareValues("INF2", "INF10")).toBeLessThan(0);
    expect(compareValues("économie", "Ecologie")).toBeGreaterThan(0);
  });
});

describe("useTableControls", () => {
  it("pagine par 25 et donne le total", () => {
    const { result } = renderHook(() => useTableControls(ROWS, { searchKeys: KEYS }));
    expect(result.current.pageRows).toHaveLength(25);
    expect(result.current.total).toBe(60);
    expect(result.current.pageCount).toBe(3);
    act(() => result.current.setPage(3));
    expect(result.current.pageRows).toHaveLength(10);
  });

  it("recherche sans tenir compte des accents ni de la casse, et revient à la page 1", () => {
    const { result } = renderHook(() => useTableControls(ROWS, { searchKeys: KEYS }));
    act(() => result.current.setPage(2));
    act(() => result.current.setQuery("ECONOMIE"));
    expect(result.current.total).toBe(30);
    expect(result.current.page).toBe(1);
  });

  it("un tri ou une nouvelle liste ramènent à la page 1", () => {
    const { result, rerender } = renderHook(({ rows }) => useTableControls(rows, { searchKeys: KEYS }), {
      initialProps: { rows: ROWS },
    });
    act(() => result.current.setPage(2));
    act(() => result.current.toggleSort("code"));
    expect(result.current.page).toBe(1);
    act(() => result.current.setPage(2));
    rerender({ rows: ROWS.slice(0, 40) });
    expect(result.current.page).toBe(1);
  });

  it("garde la page choisie juste après l'arrivée des lignes", () => {
    const { result, rerender } = renderHook(({ rows }) => useTableControls(rows, { searchKeys: KEYS }), {
      initialProps: { rows: [] },
    });
    rerender({ rows: ROWS });
    act(() => result.current.setPage(2));
    expect(result.current.page).toBe(2);
    expect(result.current.pageRows[0].code).toBe("INF26");
  });

  it("tri : croissant, décroissant, puis ordre d'origine", () => {
    const { result } = renderHook(() => useTableControls(ROWS, { searchKeys: KEYS }));
    act(() => result.current.toggleSort("code"));
    expect(result.current.pageRows[0].code).toBe("INF1");
    expect(result.current.pageRows[1].code).toBe("INF2");
    act(() => result.current.toggleSort("code"));
    expect(result.current.pageRows[0].code).toBe("INF60");
    act(() => result.current.toggleSort("code"));
    expect(result.current.sort).toBeNull();
  });

  it("les valeurs vides restent à la fin, même en décroissant", () => {
    const rows = [{ n: "B" }, { n: null }, { n: "A" }];
    const { result } = renderHook(() => useTableControls(rows, { searchKeys: ["n"] }));
    act(() => result.current.toggleSort("n"));
    expect(result.current.pageRows.map((r) => r.n)).toEqual(["A", "B", null]);
    act(() => result.current.toggleSort("n"));
    expect(result.current.pageRows.map((r) => r.n)).toEqual(["B", "A", null]);
  });

  it("une valeur de tri calculée (sortValues)", () => {
    const rows = [
      { first: "Zoé", last: "Alpha" },
      { first: "Ana", last: "Zeta" },
    ];
    const { result } = renderHook(() =>
      useTableControls(rows, { sortValues: { name: (r) => `${r.last} ${r.first}` } }),
    );
    act(() => result.current.toggleSort("name"));
    expect(result.current.pageRows[0].last).toBe("Alpha");
  });
});
