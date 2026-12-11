import { render, screen, fireEvent } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import Create from "./create";
import { getProgramsS } from "../../../services/program.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/user.service", () => ({ createStudentS: vi.fn() }));
vi.mock("../../../services/program.service", () => ({ getProgramsS: vi.fn() }));

const PROGRAMS = [
  { title: "INF", programName: "Informatique", grade: "Bachelor" },
  { title: "MGT", programName: "Gestion", grade: "Master" },
  { title: "PHY", programName: "Physique", grade: "Doctorate" },
];

const renderPage = () =>
  render(
    <MemoryRouter>
      <Create user={{ code: "EMP1" }} />
    </MemoryRouter>,
  );

describe("Création de dossier — choix du programme", () => {
  beforeEach(() => getProgramsS.mockResolvedValue(PROGRAMS));

  it.each([
    ["Baccalauréat", "INF"],
    ["Master", "MGT"],
    ["Doctorat", "PHY"],
  ])("le filtre « %s » affiche les programmes de ce niveau", async (filter, expected) => {
    renderPage();
    await screen.findByText("INF");
    fireEvent.click(screen.getByRole("button", { name: filter }));
    expect(screen.getByText(expected)).toBeInTheDocument();
    PROGRAMS.filter((p) => p.title !== expected).forEach((p) =>
      expect(screen.queryByText(p.title)).not.toBeInTheDocument(),
    );
  });
});

describe("Création de dossier — robustesse", () => {
  it("ne plante pas si la liste des programmes ne se charge pas", async () => {
    getProgramsS.mockResolvedValue({ success: false, message: "Impossible de contacter le serveur" });
    renderPage();
    expect(await screen.findByText("Aucun programme trouvé.")).toBeInTheDocument();
  });
});
