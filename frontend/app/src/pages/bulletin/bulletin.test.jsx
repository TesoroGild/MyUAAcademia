import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import Bulletin from "./bulletin";
import { getStudentBulletinS } from "../../services/bulletin.service";
import { getStudentProgramsS } from "../../services/program.service";

vi.mock("../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../services/bulletin.service", () => ({ getStudentBulletinS: vi.fn() }));
vi.mock("../../services/program.service", () => ({
  getStudentProgramsS: vi.fn(),
}));

// Par défaut, un programme en cours : la page charge alors le bulletin de ce programme
beforeEach(() => {
  getStudentProgramsS.mockResolvedValue({ success: true, programs: [{ title: "INF", status: "Enrolled" }] });
});

const renderPage = () =>
  render(
    <MemoryRouter>
      <Bulletin user={{ permanentCode: "CHEW7758200122", userRole: "Student" }} />
    </MemoryRouter>,
  );

describe("Bulletin — chargement", () => {
  it("aucune note encore (404) : pas d'erreur, la page dit qu'il n'y a pas de résultat", async () => {
    getStudentBulletinS.mockResolvedValue({ success: false, status: 404, message: "Aucune note pour le moment." });
    renderPage();
    expect(await screen.findByText("Aucun résultat disponible.")).toBeInTheDocument();
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });

  it("autre refus : affiche le message du back", async () => {
    getStudentBulletinS.mockResolvedValue({ success: false, status: 403, message: "Accès refusé." });
    renderPage();
    expect(await screen.findByRole("alert")).toHaveTextContent("Accès refusé.");
  });
});

describe("Bulletin — sans programme en cours", () => {
  it("un diplômé voit quand même ses notes", async () => {
    getStudentProgramsS.mockResolvedValue({ success: true, programs: [{ title: "INF", status: "Graduated" }] });
    getStudentBulletinS.mockResolvedValue({
      bulletins: [{ sigle: "INF1070", mention: "A", credits: 3, sessionCourse: "Hiver", yearCourse: 2026 }],
      average: 90,
    });
    renderPage();
    expect(await screen.findByText("INF1070")).toBeInTheDocument();
  });
});

describe("Bulletin — mentions du back", () => {
  it("affiche « A+ » pour APlus, et un E ne compte aucun crédit", async () => {
    getStudentBulletinS.mockResolvedValue({
      bulletins: [
        { sigle: "INF1070", mention: "APlus", credits: 3, sessionCourse: "Hiver", yearCourse: 2026 },
        { sigle: "INF2120", mention: "DMinus", credits: 3, sessionCourse: "Hiver", yearCourse: 2026 },
        { sigle: "MAT1000", mention: "E", credits: 3, sessionCourse: "Hiver", yearCourse: 2026 },
      ],
      average: 70,
    });
    renderPage();
    expect(await screen.findByText("A+")).toBeInTheDocument();
    expect(screen.getByText("D-")).toBeInTheDocument();
    expect(screen.getByText("E")).toHaveClass("text-red-700");
    expect(screen.queryByText("APlus")).not.toBeInTheDocument();
    expect(screen.getByText("Crédits réussis").parentElement).toHaveTextContent("6");
  });
});

describe("Bulletin — moyenne cumulative", () => {
  it("sur 4.3, pondérée par les crédits à partir des mentions", async () => {
    getStudentBulletinS.mockResolvedValue({
      bulletins: [
        { sigle: "INF1070", mention: "APlus", credits: 3, sessionCourse: "Hiver", yearCourse: 2026 },
        { sigle: "INF2120", mention: "B", credits: 3, sessionCourse: "Hiver", yearCourse: 2026 },
      ],
      average: 80,
    });
    renderPage();
    await screen.findByText("INF1070");
    const card = screen.getByText("Moyenne cumulative").parentElement;
    expect(card).toHaveTextContent("3.65");
    expect(card).toHaveTextContent("/ 4.3");
    expect(card).not.toHaveTextContent("5.0");
  });

  it("aucune note : « — » plutôt que 0.00", async () => {
    getStudentBulletinS.mockResolvedValue({ success: false, status: 404, message: "Aucune note pour le moment." });
    renderPage();
    await screen.findByText("Aucun résultat disponible.");
    expect(screen.getByText("Moyenne cumulative").parentElement).toHaveTextContent("—");
  });
});
