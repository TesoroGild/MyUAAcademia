import { render, screen, fireEvent, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import StudentsList from "./list";
import { getStudentsS } from "../../../services/user.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/user.service", () => ({ getStudentsS: vi.fn() }));

const mockNavigate = vi.fn();
vi.mock("react-router-dom", async () => {
  const actual = await vi.importActual("react-router-dom");
  return { ...actual, useNavigate: () => mockNavigate };
});

const STUDENTS = [
  { permanentCode: "ADM1", lastName: "Admis",   firstName: "A", dossierStatus: "admitted", counts: { total: 1, pending: 0 } },
  { permanentCode: "NEW2", lastName: "Recent",  firstName: "B", dossierStatus: "toProcess", appliedAt: "2026-11-20", counts: { total: 1, pending: 1 } },
  { permanentCode: "OLD3", lastName: "Ancien",  firstName: "C", dossierStatus: "toProcess", appliedAt: "2026-10-01", counts: { total: 3, pending: 2 } },
  { permanentCode: "REF4", lastName: "Refuse",  firstName: "D", dossierStatus: "refused",   counts: { total: 1, pending: 0 } },
  { permanentCode: "NON5", lastName: "Aucune",  firstName: "E", dossierStatus: "none",      counts: { total: 0, pending: 0 } },
];

const codesInOrder = () =>
  screen.getAllByRole("row").slice(1).map((r) => within(r).getAllByRole("cell")[0].textContent);

const renderList = (state) => {
  getStudentsS.mockResolvedValue(STUDENTS);
  render(
    <MemoryRouter initialEntries={[{ pathname: "/employee/student/list", state }]}>
      <StudentsList user={{}} />
    </MemoryRouter>
  );
};

beforeEach(() => vi.clearAllMocks());

describe("Liste des étudiants — tri et compteurs", () => {
  it("met les dossiers à traiter en premier, la plus ancienne candidature d'abord", async () => {
    renderList();
    await screen.findByText("OLD3");
    expect(codesInOrder()).toEqual(["OLD3", "NEW2", "ADM1", "REF4", "NON5"]);
  });

  it("compte chaque état de dossier, y compris « sans candidature »", async () => {
    renderList();
    await screen.findByText("OLD3");
    expect(screen.getByText("Tous (5)")).toBeInTheDocument();
    expect(screen.getByText("À traiter (2)")).toBeInTheDocument();
    expect(screen.getByText("Sans candidature (1)")).toBeInTheDocument();
  });

  it("affiche le ratio seulement pour un dossier partiellement traité", async () => {
    renderList();
    await screen.findByText("OLD3");
    expect(screen.getByText("1/3 traités")).toBeInTheDocument();
    expect(screen.getAllByText(/traités$/)).toHaveLength(1);
  });
});

describe("Liste des étudiants — filtres et navigation", () => {
  it("s'ouvre sur le filtre transmis par le tableau de bord", async () => {
    renderList({ filter: "toProcess" });
    await screen.findByText("OLD3");
    expect(codesInOrder()).toEqual(["OLD3", "NEW2"]);
  });

  it("recherche par nom", async () => {
    renderList();
    await screen.findByText("OLD3");
    fireEvent.change(screen.getByPlaceholderText(/rechercher/i), { target: { value: "refu" } });
    expect(codesInOrder()).toEqual(["REF4"]);
  });

  it("ouvre la fiche admin de l'étudiant au clic", async () => {
    renderList();
    fireEvent.click(await screen.findByText("NEW2"));
    expect(mockNavigate).toHaveBeenCalledWith("/admin/student/NEW2");
  });
});
