import { act, render, screen, fireEvent, waitFor, within } from "@testing-library/react";
import { vi } from "vitest";
import CourseEnrollment from "./course";
import { getProgramSessionCoursesS, enrollStudentsInCoursesS } from "../../../services/course.service";
import { getProgramStudentsS } from "../../../services/user.service";
import { getProgramsS } from "../../../services/program.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/course.service", () => ({
  getProgramSessionCoursesS: vi.fn(),
  enrollStudentsInCoursesS: vi.fn(),
}));
vi.mock("../../../services/user.service", () => ({ getProgramStudentsS: vi.fn() }));
vi.mock("../../../services/program.service", () => ({ getProgramsS: vi.fn() }));

const COURSE = {
  id: 21,
  courseSigle: "INF1070",
  classeName: "A-101",
  jours: "Lundi",
  startTime: "09:30",
  endTime: "12:30",
};

// Seule Date est simulée : nous sommes le 2 décembre 2026 (Automne 2026 en cours, Hiver 2027 ouvert)
beforeAll(() => {
  vi.useFakeTimers({ toFake: ["Date"] });
  vi.setSystemTime(new Date(2026, 11, 2));
});
afterAll(() => vi.useRealTimers());
beforeEach(() => {
  vi.clearAllMocks();
  getProgramsS.mockResolvedValue([{ title: "INF", programName: "Informatique", grade: "Bachelor" }]);
  getProgramStudentsS.mockResolvedValue([{ permanentCode: "CHEW7758200122", firstName: "Wei", lastName: "Chen" }]);
  getProgramSessionCoursesS.mockResolvedValue([COURSE]);
});

// La page charge les programmes au montage : on attend cette mise à jour avant d'agir,
// sinon elle arrive après le test (« not wrapped in act »)
const renderPage = async () => {
  render(<CourseEnrollment user={{}} />);
  await act(async () => {});
};

const chooseSession = (value) => fireEvent.change(screen.getByLabelText("Session"), { target: { value } });
// Choisir un programme charge ses étudiants et ses séances en parallèle : on attend les deux
const chooseProgram = async () => {
  const program = await screen.findByText("INF");
  await act(async () => fireEvent.click(program));
};

describe("Inscription par le personnel — choix de la session", () => {
  it("ne propose aucune session terminée", async () => {
    await renderPage();
    const options = within(screen.getByLabelText("Session"))
      .getAllByRole("option")
      .map((o) => o.textContent);
    expect(options).toEqual(["Sélectionner une session", "Automne 2026", "Hiver 2027", "Été 2027", "Automne 2027"]);
  });

  it("envoie l'année de la session avec le programme", async () => {
    await renderPage();
    chooseSession("Hiver|2027");
    await chooseProgram();
    await waitFor(() =>
      expect(getProgramSessionCoursesS).toHaveBeenCalledWith({
        programTitle: "INF",
        sessionCourse: "Hiver",
        yearCourse: "2027",
      }),
    );
    expect(await screen.findByText("INF1070")).toBeInTheDocument();
  });

  it("affiche le badge « hors période » pour une session en cours (locked), pas en période d'inscription", async () => {
    await renderPage();
    chooseSession("Automne|2026");
    expect(screen.getByText("Hors période")).toBeInTheDocument();
    chooseSession("Hiver|2027");
    expect(screen.queryByText("Hors période")).not.toBeInTheDocument();
  });

  it("affiche le message du back si la liste des séances ne se charge pas", async () => {
    getProgramSessionCoursesS.mockResolvedValue({
      success: false,
      status: 400,
      code: "UNKNOWN_SESSION",
      message: "Session inconnue : Printemps 2027.",
    });
    await renderPage();
    chooseSession("Hiver|2027");
    await chooseProgram();
    expect(await screen.findByText("Session inconnue : Printemps 2027.")).toBeInTheDocument();
  });
});

describe("Inscription par le personnel — envoi", () => {
  const selectAndSubmit = async () => {
    await renderPage();
    chooseSession("Automne|2026");
    await chooseProgram();
    fireEvent.click(await screen.findByText("Wei Chen"));
    fireEvent.click(await screen.findByText("INF1070"));
    await act(async () => fireEvent.click(screen.getByText("Confirmer")));
  };

  it("envoie les séances dans cCourseIdsToAdd et confirme", async () => {
    enrollStudentsInCoursesS.mockResolvedValue({ success: true });
    await selectAndSubmit();
    await waitFor(() =>
      expect(enrollStudentsInCoursesS).toHaveBeenCalledWith({
        cCourseIdsToAdd: [21],
        permanentCodes: ["CHEW7758200122"],
        programTitle: "INF",
      }),
    );
    expect(await screen.findByText("1 étudiant(s) inscrit(s) à 1 cours.")).toBeInTheDocument();
  });

  it.each([
    ["SCHEDULE_CONFLICT", "Conflit avec INF1070 (Lundi 09:30)."],
    ["MAX_COURSES_REACHED", "Maximum 5 cours par session (Automne 2026)."],
    ["NOT_IN_PROGRAM", "INF1070 ne fait pas partie d'un programme auquel l'étudiant est inscrit."],
    ["SESSION_FINISHED", "La session Automne 2026 est terminée."],
  ])("%s : affiche le message du back", async (code, message) => {
    enrollStudentsInCoursesS.mockResolvedValue({ success: false, status: 409, code, message });
    await selectAndSubmit();
    expect(await screen.findByText(message)).toBeInTheDocument();
  });
});
