import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import ProfessorRooms from "./rooms";
import { getClassroomsS, getClassesCoursesS } from "../../../services/course.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/course.service", () => ({ getClassroomsS: vi.fn(), getClassesCoursesS: vi.fn() }));

const renderPage = () =>
  render(
    <MemoryRouter>
      <ProfessorRooms user={{ code: "P1", userRole: "Professor" }} />
    </MemoryRouter>,
  );

describe("Salles (professeur) — chargement", () => {
  it("affiche le message du back au lieu d'une liste de salles vide", async () => {
    getClassroomsS.mockResolvedValue({ success: false, status: 403, message: "Accès refusé." });
    getClassesCoursesS.mockResolvedValue([]);
    renderPage();
    expect(await screen.findByRole("alert")).toHaveTextContent("Accès refusé.");
  });

  it("chargement réussi : aucun message", async () => {
    getClassroomsS.mockResolvedValue([{ classeName: "A-101", typeOfClasse: "Classe", capacity: 40 }]);
    getClassesCoursesS.mockResolvedValue([]);
    renderPage();
    expect(await screen.findByText("A-101")).toBeInTheDocument();
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });
});
