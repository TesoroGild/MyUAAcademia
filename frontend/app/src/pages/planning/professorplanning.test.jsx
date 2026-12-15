import { render, screen } from "@testing-library/react";
import { vi } from "vitest";
import { ProfessorAcademicPlanning } from "./professorplanning";
import { getProfCourseS } from "../../services/course.service";

vi.mock("../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../services/course.service", () => ({ getProfCourseS: vi.fn() }));

beforeAll(() => {
  vi.useFakeTimers({ toFake: ["Date"] });
  vi.setSystemTime(new Date(2026, 11, 3, 10));
});
afterAll(() => vi.useRealTimers());

describe("Planning professeur", () => {
  it("ne montre que la session en cours, jamais un mélange de sessions ou d'années", async () => {
    getProfCourseS.mockResolvedValue({
      success: true,
      courses: [
        {
          id: 1,
          courseSigle: "INF-AUT26",
          classeName: "A-101",
          jours: "Jeudi",
          startTime: "09:00",
          endTime: "12:00",
          sessionCourse: "Automne",
          yearCourse: "2026",
          taughtBy: "P1",
        },
        {
          id: 2,
          courseSigle: "INF-AUT25",
          classeName: "A-102",
          jours: "Mardi",
          startTime: "09:00",
          endTime: "12:00",
          sessionCourse: "Automne",
          yearCourse: "2025",
          taughtBy: "P1",
        },
        {
          id: 3,
          courseSigle: "INF-HIV27",
          classeName: "A-103",
          jours: "Lundi",
          startTime: "09:00",
          endTime: "12:00",
          sessionCourse: "Hiver",
          yearCourse: "2027",
          taughtBy: "P1",
        },
      ],
    });
    render(<ProfessorAcademicPlanning user={{ code: "P1", userRole: "Professor" }} />);
    expect(await screen.findByText("Automne 2026 · 1 cours assigné")).toBeInTheDocument();
    expect(screen.queryByText("INF-AUT25")).not.toBeInTheDocument();
    expect(screen.queryByText("INF-HIV27")).not.toBeInTheDocument();
  });

  it("cours impossibles à charger : le message du back au lieu d'un planning vide", async () => {
    getProfCourseS.mockResolvedValue({ success: false, status: 403, message: "Accès refusé." });
    render(<ProfessorAcademicPlanning user={{ code: "P1", userRole: "Professor" }} />);
    expect(await screen.findByRole("alert")).toHaveTextContent("Accès refusé.");
  });
});
