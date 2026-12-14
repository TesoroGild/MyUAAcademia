import { act, fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import AssignProfessor from "./assignprofessor";
import { getProgramsS } from "../../../services/program.service";
import { getClassesCoursesByProgramS } from "../../../services/course.service";
import { getEmployeesS } from "../../../services/employee.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/program.service", () => ({ getProgramsS: vi.fn() }));
vi.mock("../../../services/employee.service", () => ({ getEmployeesS: vi.fn() }));
vi.mock("../../../services/course.service", () => ({
  getClassesCoursesByProgramS: vi.fn(),
  assignProfessorToClasseCourseS: vi.fn(),
}));

const renderPage = async () => {
  render(
    <MemoryRouter>
      <AssignProfessor user={{ code: "emp1", userRole: "Admin" }} />
    </MemoryRouter>,
  );
  await act(async () => {});
};

beforeEach(() => {
  vi.clearAllMocks();
  getProgramsS.mockResolvedValue([{ title: "INF-BAC", programName: "Informatique", grade: "Bachelor" }]);
  getEmployeesS.mockResolvedValue([{ code: "P1", firstName: "Marie", lastName: "Dupont", userRole: "Professor" }]);
});

describe("Attribuer un prof — chargements refusés", () => {
  it("programmes impossibles à charger : le message du back", async () => {
    getProgramsS.mockResolvedValue({ success: false, status: 500, message: "Une erreur inattendue est survenue." });
    await renderPage();
    expect(await screen.findByText("Une erreur inattendue est survenue.")).toBeInTheDocument();
  });

  it("séances du programme impossibles à charger : le message du back, au lieu d'une liste vide", async () => {
    getClassesCoursesByProgramS.mockResolvedValue({ success: false, status: 403, message: "Accès refusé." });
    await renderPage();
    await act(async () => fireEvent.click(screen.getByText("INF-BAC")));
    expect(await screen.findByText("Accès refusé.")).toBeInTheDocument();
  });
});
