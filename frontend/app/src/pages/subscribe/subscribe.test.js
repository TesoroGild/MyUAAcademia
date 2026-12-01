import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { vi } from "vitest";
import Subscribe from "./subscribe";
import { getAvailableCoursesS, getStudentSessionCoursesS, enrollStudentsInCoursesS } from "../../services/course.service";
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
const COURSE = { id: 7, sigle: "INF101", fullName: "Programmation", credits: 3, jours: "lundi", startTime: "09:00", endTime: "12:00", programTitle: "INF" };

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
    await waitFor(() => expect(getStudentSessionCoursesS).toHaveBeenCalledWith({
      permanentCode: "ABCD12345678", yearCourse: "2027", sessionCourse: "Hiver",
    }));
    expect(getAvailableCoursesS).toHaveBeenCalledWith({ winter: true, summer: false, autumn: false }, "ABCD12345678");
    expect(screen.getByText(/sans frais jusqu.au 19 janvier/)).toBeInTheDocument();
  });

  it("début septembre, propose les deux sessions ouvertes et permet de changer", async () => {
    at(2026, 9, 10);
    render(<Subscribe user={user} />);
    fireEvent.click(await screen.findByText("Hiver 2027"));
    await waitFor(() => expect(getStudentSessionCoursesS).toHaveBeenLastCalledWith(
      expect.objectContaining({ yearCourse: "2027", sessionCourse: "Hiver" })
    ));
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

    await waitFor(() => expect(enrollStudentsInCoursesS).toHaveBeenCalledWith({
      cCourseIdsToAdd: [7], cCourseIdsToDrop: [], permanentCodes: ["ABCD12345678"], programTitle: "INF",
    }));
    expect(await screen.findByText("Modifications enregistrées.")).toBeInTheDocument();
  });

  it("refuse un cours en conflit avec un cours déjà suivi", async () => {
    at(2026, 12, 10);
    getStudentSessionCoursesS.mockResolvedValue({ success: true, courses: [
      { id: 1, courseSigle: "MAT100", classeName: "A-101", jours: "lundi", startTime: "09:00", endTime: "12:00" },
    ] });
    render(<Subscribe user={user} />);
    fireEvent.click(await screen.findByText("Ajouter"));
    expect(await screen.findByText(/Conflit d'horaire avec MAT100/)).toBeInTheDocument();
  });

  it("ne plante pas si la liste des cours ne se charge pas", async () => {
    at(2026, 12, 10);
    getAvailableCoursesS.mockResolvedValue({ success: false, message: "Erreur" });
    render(<Subscribe user={user} />);
    expect(await screen.findByText("Aucun cours disponible.")).toBeInTheDocument();
  });
});
