import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import Progress from "./progress";
import { getProgramCoursesS, getStudentCoursesS } from "../../services/course.service";
import { getStudentProgramsS } from "../../services/program.service";

vi.mock("../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../services/course.service", () => ({ getProgramCoursesS: vi.fn(), getStudentCoursesS: vi.fn() }));
vi.mock("../../services/program.service", () => ({ getStudentProgramsS: vi.fn() }));

const renderPage = () =>
  render(
    <MemoryRouter>
      <Progress user={{ permanentCode: "CHEW7758200122", userRole: "Student" }} />
    </MemoryRouter>,
  );

beforeEach(() => {
  vi.clearAllMocks();
  getStudentProgramsS.mockResolvedValue({ success: true, programs: [{ title: "INF", status: "Enrolled" }] });
  getStudentCoursesS.mockResolvedValue({ success: true, courses: [] });
  getProgramCoursesS.mockResolvedValue([]);
});

describe("Cheminement — chargements refusés", () => {
  it("cours du programme impossibles à charger : le message du back", async () => {
    getProgramCoursesS.mockResolvedValue({
      success: false,
      status: 500,
      message: "Une erreur inattendue est survenue.",
    });
    renderPage();
    expect(await screen.findByRole("alert")).toHaveTextContent("Une erreur inattendue est survenue.");
  });

  it("cours suivis refusés : le message reste, même si les cours du programme se chargent", async () => {
    getStudentCoursesS.mockResolvedValue({ success: false, status: 403, message: "Accès refusé." });
    renderPage();
    expect(await screen.findByRole("alert")).toHaveTextContent("Accès refusé.");
    await new Promise((r) => setTimeout(r, 20));
    expect(screen.getByRole("alert")).toHaveTextContent("Accès refusé.");
  });
});
