import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import Progress from "./progress";
import { getProgramCoursesS, getStudentCoursesS, getStudentSessionCoursesS } from "../../services/course.service";
import { getStudentBulletinS } from "../../services/bulletin.service";
import { getStudentProgramsS } from "../../services/program.service";

vi.mock("../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../services/course.service", () => ({
  getProgramCoursesS: vi.fn(),
  getStudentCoursesS: vi.fn(),
  getStudentSessionCoursesS: vi.fn(),
}));
vi.mock("../../services/bulletin.service", () => ({ getStudentBulletinS: vi.fn() }));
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
  getStudentBulletinS.mockResolvedValue({ success: false, status: 404, message: "Aucune note pour le moment." });
  getStudentSessionCoursesS.mockResolvedValue({ success: true, courses: [] });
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

describe("Cheminement — statut de chaque cours", () => {
  const statusOf = (sigle) => screen.getByText(sigle).closest("div.border");

  it("les notes du bulletin décident : réussi, échoué ; sans note : en cours ou inscrit (session future)", async () => {
    getProgramCoursesS.mockResolvedValue(
      ["INF1070", "INF2120", "MAT1000", "INF3000", "BIO1000"].map((sigle) => ({ sigle, fullName: `Cours ${sigle}` })),
    );
    getStudentCoursesS.mockResolvedValue({
      success: true,
      courses: ["INF1070", "INF2120", "MAT1000", "INF3000"].map((sigle) => ({ sigle })),
    });
    getStudentBulletinS.mockResolvedValue({
      bulletins: [
        { sigle: "INF1070", mention: "APlus" },
        { sigle: "MAT1000", mention: "E" },
      ],
    });
    // INF3000 : inscrit à une session qui n'a pas commencé
    getStudentSessionCoursesS.mockImplementation(async ({ sessionCourse }) => ({
      success: true,
      courses: sessionCourse ? [{ courseSigle: "INF3000" }] : [],
    }));
    renderPage();

    expect(await screen.findByText("Réussi", { selector: "span span" })).toBeInTheDocument();
    expect(statusOf("INF1070")).toHaveTextContent("Réussi");
    expect(statusOf("MAT1000")).toHaveTextContent("Échoué");
    expect(statusOf("INF2120")).toHaveTextContent("En cours");
    expect(statusOf("INF3000")).toHaveTextContent("Inscrit");
    expect(statusOf("BIO1000")).toHaveTextContent("À prendre");
    expect(screen.getByText(/1 cours réussi sur 5/)).toBeInTheDocument();
    expect(screen.queryByRole("alert")).not.toBeInTheDocument(); // pas de note encore = pas une erreur
  });

  it("bulletin refusé (autre que 404) : le message du back", async () => {
    getStudentBulletinS.mockResolvedValue({ success: false, status: 403, message: "Accès refusé au bulletin." });
    renderPage();
    expect(await screen.findByRole("alert")).toHaveTextContent("Accès refusé au bulletin.");
  });
});
