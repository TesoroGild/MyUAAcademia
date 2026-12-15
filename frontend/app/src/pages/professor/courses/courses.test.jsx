import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import ProfessorCourses from "./courses";
import { getProfCourseS } from "../../../services/course.service";
import { getStudentsInProgramS } from "../../../services/user.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/course.service", () => ({ getProfCourseS: vi.fn() }));
vi.mock("../../../services/user.service", () => ({ getStudentsInProgramS: vi.fn() }));

const PROF = { code: "P1", userRole: "Professor" };
const COURSE = { id: 7, courseSigle: "INF1070", programTitle: "INF-BAC", grade: "Bachelor", taughtBy: "P1" };

const renderPage = (state) =>
  render(
    <MemoryRouter initialEntries={[{ pathname: "/professor/courses", state }]}>
      <ProfessorCourses user={PROF} />
    </MemoryRouter>,
  );

beforeEach(() => {
  vi.clearAllMocks();
  getProfCourseS.mockResolvedValue({ success: true, courses: [COURSE] });
});

describe("Cours dispensés — erreurs", () => {
  it("cours impossibles à charger : le message du back, sans planter la page", async () => {
    getProfCourseS.mockResolvedValue({ success: false, status: 500, message: "Une erreur inattendue est survenue." });
    renderPage();
    expect(await screen.findByRole("alert")).toHaveTextContent("Une erreur inattendue est survenue.");
    expect(screen.getByText("Aucun cours assigné pour le moment.")).toBeInTheDocument();
  });

  it("étudiants refusés (403 NOT_OWNER) : le message du back", async () => {
    getStudentsInProgramS.mockResolvedValue({
      success: false,
      status: 403,
      code: "NOT_OWNER",
      message: "Vous ne pouvez consulter que les étudiants de vos séances.",
    });
    renderPage({ classeCourse: COURSE });
    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Vous ne pouvez consulter que les étudiants de vos séances.",
    );
  });
});

describe("Cours dispensés — arrivée depuis le tableau de bord", () => {
  it("ouvre directement la liste des étudiants de la séance choisie", async () => {
    getStudentsInProgramS.mockResolvedValue({
      success: true,
      students: [{ permanentCode: "CHEW7758200122", firstName: "Wei", lastName: "Chen" }],
    });
    renderPage({ classeCourse: COURSE });
    expect(await screen.findByText("CHEW7758200122")).toBeInTheDocument();
    expect(getStudentsInProgramS).toHaveBeenCalledWith(7);
  });
});
