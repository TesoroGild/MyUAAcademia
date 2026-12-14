import { render, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { vi } from "vitest";
import ProgramsByGrade from "./progsbygrade";
import { getProgramsByGradeS } from "../../../services/program.service";

vi.mock("../../../services/program.service", () => ({ getProgramsByGradeS: vi.fn() }));

const renderAt = (grade) =>
  render(
    <MemoryRouter initialEntries={[`/programs/${grade}`]}>
      <Routes>
        <Route path="/programs/:grade" element={<ProgramsByGrade />} />
      </Routes>
    </MemoryRouter>,
  );

describe("Programmes par niveau (page publique) — chargement", () => {
  it("refus ou panne : le message du back au lieu d'une page vide", async () => {
    getProgramsByGradeS.mockResolvedValue({
      success: false,
      status: 500,
      message: "Une erreur inattendue est survenue.",
    });
    renderAt("Bachelor");
    expect(await screen.findByRole("alert")).toHaveTextContent("Une erreur inattendue est survenue.");
  });

  it("chargement réussi : aucun message", async () => {
    getProgramsByGradeS.mockResolvedValue({
      success: true,
      programs: [{ title: "INF-BAC", programName: "Informatique", grade: "Bachelor", descriptions: "…" }],
    });
    renderAt("Bachelor");
    expect(await screen.findByText(/Informatique/)).toBeInTheDocument();
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });
});
