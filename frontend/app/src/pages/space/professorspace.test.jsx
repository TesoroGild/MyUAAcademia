import { fireEvent, render, screen, within } from "@testing-library/react";
import { MemoryRouter, Route, Routes, useLocation } from "react-router-dom";
import { vi } from "vitest";
import ProfessorSpace from "./professorspace";
import { getProfCourseS } from "../../services/course.service";
import { getStudentsInProgramS } from "../../services/user.service";

vi.mock("../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../services/course.service", () => ({ getProfCourseS: vi.fn() }));
vi.mock("../../services/user.service", () => ({ getStudentsInProgramS: vi.fn() }));

const PROF = { code: "P1", firstName: "Marie", userRole: "Professor" };
const course = (id, sigle, session, year) => ({
  id,
  courseSigle: sigle,
  sessionCourse: session,
  yearCourse: year,
  programTitle: "INF-BAC",
  jours: "Lundi",
  startTime: "09:30",
  endTime: "12:30",
  classeName: "A-101",
  taughtBy: "P1",
});

// Page cible factice : montre la séance reçue par la navigation
const Target = () => <p>Cible — {useLocation().state?.classeCourse?.courseSigle}</p>;

const renderPage = () =>
  render(
    <MemoryRouter initialEntries={["/professorspace"]}>
      <Routes>
        <Route path="/professorspace" element={<ProfessorSpace user={PROF} />} />
        <Route path="/professor/grades" element={<Target />} />
        <Route path="/professor/courses" element={<Target />} />
      </Routes>
    </MemoryRouter>,
  );

const statValue = (label) => within(screen.getByText(label).parentElement).getByText(/^(\d+|—)$/);

beforeEach(() => {
  vi.clearAllMocks();
  vi.useFakeTimers({ toFake: ["Date"] });
  vi.setSystemTime(new Date(2026, 9, 15)); // 15 octobre 2026 : session Automne 2026
});

afterEach(() => vi.useRealTimers());

describe("Tableau de bord professeur — vraies données", () => {
  it("n'affiche que les cours de la session en cours, avec les étudiants et les notes à saisir", async () => {
    getProfCourseS.mockResolvedValue({
      success: true,
      courses: [
        course(1, "INF1070", "Automne", "2026"),
        course(2, "INF2120", "Automne", 2026),
        course(3, "MAT1000", "Hiver", "2027"),
      ],
    });
    getStudentsInProgramS.mockImplementation(async (id) => ({
      success: true,
      students: id === 1 ? [{ mention: "A" }, { mention: "" }, {}] : [{ mention: "B" }],
    }));
    renderPage();

    expect(await screen.findByText("INF1070")).toBeInTheDocument();
    expect(screen.getByText("INF2120")).toBeInTheDocument();
    expect(screen.queryByText("MAT1000")).not.toBeInTheDocument();
    expect(statValue("Cours dispensés")).toHaveTextContent("2");
    expect(statValue("Étudiants encadrés")).toHaveTextContent("4");
    expect(statValue("Notes à saisir")).toHaveTextContent("2");
    expect(getStudentsInProgramS).toHaveBeenCalledTimes(2);
  });

  it("aucun cours cette session : un message au lieu de cartes à zéro", async () => {
    getProfCourseS.mockResolvedValue({ success: true, courses: [course(3, "MAT1000", "Hiver", "2027")] });
    renderPage();
    expect(await screen.findByText("Aucun cours pour la session Automne 2026.")).toBeInTheDocument();
    expect(screen.queryByText("Cours dispensés")).not.toBeInTheDocument();
  });

  it("cours refusés (403 NOT_OWNER) : le message du back", async () => {
    getProfCourseS.mockResolvedValue({
      success: false,
      status: 403,
      code: "NOT_OWNER",
      message: "Vous ne pouvez consulter que vos propres séances.",
    });
    renderPage();
    expect(await screen.findByRole("alert")).toHaveTextContent("Vous ne pouvez consulter que vos propres séances.");
  });

  it("étudiants d'un cours en échec : « — » au lieu d'un chiffre faux, et le message", async () => {
    getProfCourseS.mockResolvedValue({ success: true, courses: [course(1, "INF1070", "Automne", "2026")] });
    getStudentsInProgramS.mockResolvedValue({
      success: false,
      status: 500,
      message: "Une erreur inattendue est survenue.",
    });
    renderPage();
    expect(await screen.findByRole("alert")).toHaveTextContent("Une erreur inattendue est survenue.");
    expect(statValue("Étudiants encadrés")).toHaveTextContent("—");
    expect(statValue("Notes à saisir")).toHaveTextContent("—");
  });

  it("les raccourcis transmettent la séance aux pages de notes et d'étudiants", async () => {
    getProfCourseS.mockResolvedValue({ success: true, courses: [course(1, "INF1070", "Automne", "2026")] });
    getStudentsInProgramS.mockResolvedValue({ success: true, students: [] });
    renderPage();
    fireEvent.click(await screen.findByText("Saisir les notes"));
    expect(await screen.findByText("Cible — INF1070")).toBeInTheDocument();
  });

  it("pendant les vacances : reste sur la session qui vient de finir, et annonce la suivante", async () => {
    vi.setSystemTime(new Date(2026, 11, 28));
    getProfCourseS.mockResolvedValue({
      success: true,
      courses: [course(1, "INF1070", "Automne", "2026"), course(3, "MAT1000", "Hiver", "2027")],
    });
    getStudentsInProgramS.mockResolvedValue({ success: true, students: [{ mention: "" }] });
    renderPage();

    expect(await screen.findByText("INF1070")).toBeInTheDocument();
    expect(screen.queryByText("MAT1000")).not.toBeInTheDocument();
    expect(screen.getByText("Session Automne 2026 (terminée) · Prochaine : Hiver 2027")).toBeInTheDocument();
    expect(statValue("Notes à saisir")).toHaveTextContent("1");
  });
});
