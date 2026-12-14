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
