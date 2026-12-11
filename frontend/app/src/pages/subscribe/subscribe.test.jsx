import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { vi } from "vitest";
import Subscribe from "./subscribe";
import {
  getAvailableCoursesS,
  getStudentSessionCoursesS,
  enrollStudentsInCoursesS,
} from "../../services/course.service";
import { getStudentProgramsS } from "../../services/program.service";

vi.mock("../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../services/course.service", () => ({
  getAvailableCoursesS: vi.fn(),
  getStudentSessionCoursesS: vi.fn(),
  enrollStudentsInCoursesS: vi.fn(),
}));
vi.mock("../../services/program.service", () => ({ getStudentProgramsS: vi.fn() }));

const user = { permanentCode: "ABCD12345678" };
const PROGRAMS = [{ title: "INF", programName: "Informatique", status: "Enrolled" }];
const COURSE = {
  id: 7,
  sigle: "INF101",
  fullName: "Programmation",
  credits: 3,
  jours: "lundi",
  startTime: "09:00",
  endTime: "12:00",
  programTitle: "INF",
};

// Seule Date est simulée, pour placer la page à une date précise
const at = (y, m, d) => vi.setSystemTime(new Date(y, m - 1, d));

beforeAll(() => vi.useFakeTimers({ toFake: ["Date"] }));
afterAll(() => vi.useRealTimers());
beforeEach(() => {
  vi.clearAllMocks();
  getStudentSessionCoursesS.mockResolvedValue({ success: true, courses: [] });
  getStudentProgramsS.mockResolvedValue({ success: true, programs: PROGRAMS });
  getAvailableCoursesS.mockResolvedValue([COURSE]);
});

describe("Inscription aux cours — année et sessions ouvertes", () => {
  it("en décembre, inscrit à l'Hiver de l'année SUIVANTE", async () => {
    at(2026, 12, 10);
    render(<Subscribe user={user} />);
    expect(await screen.findByText("Session Hiver 2027")).toBeInTheDocument();
    await waitFor(() =>
      expect(getStudentSessionCoursesS).toHaveBeenCalledWith({
        permanentCode: "ABCD12345678",
        yearCourse: "2027",
        sessionCourse: "Hiver",
      }),
    );
    expect(getAvailableCoursesS).toHaveBeenCalledWith({ sessionCourse: "Hiver", yearCourse: "2027" }, "ABCD12345678");
    expect(screen.getByText(/sans frais jusqu.au 19 janvier/)).toBeInTheDocument();
  });

  it("début septembre, propose les deux sessions ouvertes et permet de changer", async () => {
    at(2026, 9, 10);
    render(<Subscribe user={user} />);
    fireEvent.click(await screen.findByText("Hiver 2027"));
    await waitFor(() =>
      expect(getStudentSessionCoursesS).toHaveBeenLastCalledWith(
        expect.objectContaining({ yearCourse: "2027", sessionCourse: "Hiver" }),
      ),
    );
    expect(screen.getByText("Automne 2026")).toBeInTheDocument();
  });

  it("pendant la période d'abandon, affiche la date limite et un bouton désactivé", async () => {
    at(2027, 2, 15);
    render(<Subscribe user={user} />);
    expect(await screen.findByText(/peut être abandonné jusqu.au 13 mars/)).toBeInTheDocument();
    expect(screen.getByText("Abandonner un cours")).toBeDisabled();
  });
});

describe("Inscription aux cours — envoi", () => {
  it("envoie le titre du programme (et pas l'objet) et vide les sélections après succès", async () => {
    at(2026, 12, 10);
    enrollStudentsInCoursesS.mockResolvedValue({ success: true });
    render(<Subscribe user={user} />);
    fireEvent.click(await screen.findByText("Ajouter"));
    fireEvent.click(screen.getByText("Confirmer l'inscription"));

    await waitFor(() =>
      expect(enrollStudentsInCoursesS).toHaveBeenCalledWith({
        cCourseIdsToAdd: [7],
        cCourseIdsToDrop: [],
        permanentCodes: ["ABCD12345678"],
        programTitle: "INF",
      }),
    );
    expect(await screen.findByText("Modifications enregistrées.")).toBeInTheDocument();
  });

  it.each([
    ["chevauchement partiel", "10:30", "13:00", true],
    ["même créneau", "09:00", "12:00", true],
    ["créneau qui touche sans chevaucher", "12:00", "15:00", false],
  ])("conflit avec un cours déjà suivi : %s", async (_, startTime, endTime, conflict) => {
    at(2026, 12, 10);
    getStudentSessionCoursesS.mockResolvedValue({
      success: true,
      courses: [
        { id: 1, courseSigle: "MAT100", classeName: "A-101", jours: "lundi", startTime: "09:00", endTime: "12:00" },
      ],
    });
    getAvailableCoursesS.mockResolvedValue([{ ...COURSE, jours: "Lundi", startTime, endTime }]);
    render(<Subscribe user={user} />);
    fireEvent.click(await screen.findByText("Ajouter"));
    if (conflict) {
      expect(await screen.findByText(/Conflit d'horaire avec MAT100/)).toBeInTheDocument();
    } else {
      expect(screen.queryByText(/Conflit d'horaire/)).not.toBeInTheDocument();
      expect(screen.getByText("AJOUT")).toBeInTheDocument();
    }
  });

  it("affiche le message du back pour un refus 409 (ex. conflit détecté côté serveur)", async () => {
    at(2026, 12, 10);
    enrollStudentsInCoursesS.mockResolvedValue({
      success: false,
      code: "SCHEDULE_CONFLICT",
      message: "Conflit avec MAT100 (lundi 09:00).",
    });
    render(<Subscribe user={user} />);
    fireEvent.click(await screen.findByText("Ajouter"));
    fireEvent.click(screen.getByText("Confirmer l'inscription"));
    expect(await screen.findByText("Conflit avec MAT100 (lundi 09:00).")).toBeInTheDocument();
  });

  it.each([
    ["MAX_COURSES_REACHED", "Maximum 5 cours par session (Hiver 2027)."],
    ["NOT_IN_PROGRAM", "ECO100 ne fait pas partie de votre programme."],
    ["SCHEDULE_CONFLICT", "Conflit avec INF1070 (Lundi 09:30)."],
  ])("%s : affiche le message et garde la sélection pour la corriger", async (code, message) => {
    at(2026, 12, 10);
    enrollStudentsInCoursesS.mockResolvedValue({ success: false, status: 409, code, message });
    render(<Subscribe user={user} />);
    fireEvent.click(await screen.findByText("Ajouter"));
    fireEvent.click(screen.getByText("Confirmer l'inscription"));
    expect(await screen.findByText(message)).toBeInTheDocument();
    expect(screen.getByText("AJOUT")).toBeInTheDocument();
    expect(getAvailableCoursesS).toHaveBeenCalledTimes(1);
  });

  it.each(["REGISTRATION_CLOSED", "SESSION_FINISHED"])("%s : affiche le message et recharge la page", async (code) => {
    at(2026, 12, 10);
    enrollStudentsInCoursesS.mockResolvedValue({ success: false, status: 409, code, message: "Session fermée." });
    render(<Subscribe user={user} />);
    fireEvent.click(await screen.findByText("Ajouter"));
    fireEvent.click(screen.getByText("Confirmer l'inscription"));
    expect(await screen.findByText("Session fermée.")).toBeInTheDocument();
    await waitFor(() => expect(getAvailableCoursesS).toHaveBeenCalledTimes(2));
  });

  it("ne plante pas si la liste des cours ne se charge pas", async () => {
    at(2026, 12, 10);
    getAvailableCoursesS.mockResolvedValue({ success: false, message: "Erreur" });
    render(<Subscribe user={user} />);
    expect(await screen.findByText("Aucun cours disponible.")).toBeInTheDocument();
  });
});
