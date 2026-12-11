import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { vi } from "vitest";
import Inscription from "./inscription";
import { createApplicationsForStudentS, getProgramsS } from "../../../services/program.service";
import { getStudentsS } from "../../../services/user.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/program.service", () => ({
  getProgramsS: vi.fn(),
  createApplicationsForStudentS: vi.fn(),
}));
vi.mock("../../../services/user.service", () => ({ getStudentsS: vi.fn() }));

const PROGRAMS = [
  { title: "INF", grade: "Bachelor", programName: "Informatique", faculty: "Sciences" },
  { title: "MBA", grade: "Master", programName: "Gestion", faculty: "Gestion" },
];
const STUDENTS = [
  { permanentCode: "AAA1", firstName: "Alice", lastName: "Martin" },
  { permanentCode: "BBB2", firstName: "Bruno", lastName: "Roy" },
];

beforeEach(() => {
  vi.clearAllMocks();
  getProgramsS.mockResolvedValue(PROGRAMS);
  getStudentsS.mockResolvedValue(STUDENTS);
});

describe("Inscription à un programme — filtre de niveau", () => {
  it("filtre les programmes par grade (enum) et affiche le libellé français", async () => {
    render(<Inscription user={{}} />);
    await screen.findByText("INF");
    // « Baccalauréat » a une clé différente de son libellé (Bachelor) : c'est ce cas qui était cassé
    fireEvent.click(screen.getByRole("button", { name: "Baccalauréat" }));
    expect(screen.getByText("INF")).toBeInTheDocument();
    expect(screen.queryByText("MBA")).not.toBeInTheDocument();
  });
});

describe("Inscription à un programme — succès partiel", () => {
  it("garde sélectionnés seulement les étudiants refusés, avec le message du back", async () => {
    createApplicationsForStudentS.mockImplementation(({ permanentCode }) =>
      Promise.resolve(
        permanentCode === "AAA1" ? { success: true } : { success: false, message: "Candidature déjà existante." },
      ),
    );
    render(<Inscription user={{}} />);

    fireEvent.click(await screen.findByText("INF"));
    fireEvent.click(await screen.findByText("Alice Martin"));
    fireEvent.click(screen.getByText("Bruno Roy"));
    fireEvent.click(screen.getByText("Confirmer l'inscription"));

    expect(
      await screen.findByText(/1 réussie\(s\), 1 refusée\(s\) — BBB2 : Candidature déjà existante\./),
    ).toBeInTheDocument();
    expect(createApplicationsForStudentS).toHaveBeenCalledWith({ permanentCode: "AAA1", titles: ["INF"] });
    expect(createApplicationsForStudentS).toHaveBeenCalledWith({ permanentCode: "BBB2", titles: ["INF"] });
    expect(screen.getByText("1 étudiant(s) sélectionné(s)")).toBeInTheDocument();
  });

  it("vide la sélection quand tout réussit", async () => {
    createApplicationsForStudentS.mockResolvedValue({ success: true });
    render(<Inscription user={{}} />);
    fireEvent.click(await screen.findByText("INF"));
    fireEvent.click(await screen.findByText("Alice Martin"));
    fireEvent.click(screen.getByText("Confirmer l'inscription"));

    expect(await screen.findByText("1 étudiant(s) inscrit(s) au programme INF.")).toBeInTheDocument();
    expect(screen.getByText("0 étudiant(s) sélectionné(s)")).toBeInTheDocument();
  });

  it("ne plante pas si la liste des étudiants ne se charge pas", async () => {
    getStudentsS.mockResolvedValue({ success: false, message: "Accès refusé." });
    render(<Inscription user={{}} />);
    expect(await screen.findByText("Accès refusé.")).toBeInTheDocument();
    await waitFor(() => expect(screen.getByText("Aucun étudiant trouvé.")).toBeInTheDocument());
  });
});
