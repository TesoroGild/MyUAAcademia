import { act, fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import AddStudentsNotes from "./addnotes";
import { addNotesS } from "../../../services/bulletin.service";
import { getProfCourseS } from "../../../services/course.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/course.service", () => ({
  getProfCourseS: vi.fn().mockResolvedValue({ success: true, courses: [] }),
}));
vi.mock("../../../services/bulletin.service", () => ({ addNotesS: vi.fn() }));
vi.mock("../../../services/user.service", () => ({
  getStudentsInProgramS: vi.fn().mockResolvedValue({
    success: true,
    students: [
      { permanentCode: "CHEW7758200122", firstName: "Wei", lastName: "Chen", grade: "", mention: "" },
      { permanentCode: "GONE7", firstName: "Ana", lastName: "Gone", grade: "", mention: "" },
    ],
  }),
}));

// Arrivée directe sur la saisie d'un cours (comme depuis « Cours dispensés »)
const renderPage = async () => {
  render(
    <MemoryRouter
      initialEntries={[{ pathname: "/professor/grades", state: { classeCourse: { id: 21, courseSigle: "INF1070" } } }]}
    >
      <AddStudentsNotes user={{ code: "PROF1", userRole: "Professor" }} />
    </MemoryRouter>,
  );
  await screen.findByText("GONE7");
};

beforeEach(() => addNotesS.mockReset());

const save = () => act(async () => fireEvent.click(screen.getByText("Enregistrer les notes")));

describe("Saisie des notes — lot refusé", () => {
  it("surligne les lignes nommées par le back et affiche son message", async () => {
    addNotesS.mockResolvedValue({
      success: false,
      status: 404,
      message: "Étudiants introuvables : GONE7. Aucune note n'a été enregistrée.",
      errors: { permanentCodes: ["GONE7"] },
    });
    await renderPage();
    await save();

    expect(await screen.findByText(/Étudiants introuvables : GONE7/)).toBeInTheDocument();
    expect(screen.getByText("GONE7").closest("tr")).toHaveClass("bg-red-50");
    expect(screen.getByText("CHEW7758200122").closest("tr")).not.toHaveClass("bg-red-50");
  });
});

describe("Saisie des notes — cours du prof", () => {
  it("cours impossibles à charger : le message du back au lieu d'une liste vide", async () => {
    getProfCourseS.mockResolvedValueOnce({
      success: false,
      status: 500,
      message: "Une erreur inattendue est survenue.",
    });
    render(
      <MemoryRouter>
        <AddStudentsNotes user={{ code: "PROF1", userRole: "Professor" }} />
      </MemoryRouter>,
    );
    expect(await screen.findByText("Une erreur inattendue est survenue.")).toBeInTheDocument();
  });
});
