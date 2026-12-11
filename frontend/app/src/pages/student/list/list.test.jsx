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

const INF = (status) => ({
  title: "BAC-INF",
  faculty: "Sciences",
  department: "Informatique",
  status,
  hasFinished: false,
});
const MATH = (status) => ({
  title: "CERT-MAT",
  faculty: "Sciences",
  department: "Mathématiques",
  status,
  hasFinished: false,
});
const DRT = (status) => ({ title: "BAC-DRT", faculty: "Droit", department: "Droit civil", status, hasFinished: false });

const STUDENTS = [
  {
    permanentCode: "ADM1",
    lastName: "Admis",
    firstName: "A",
    dossierStatus: "admitted",
    counts: { total: 1, pending: 0 },
    programs: [INF("Enrolled")],
  },
  {
    permanentCode: "NEW2",
    lastName: "Recent",
    firstName: "B",
    dossierStatus: "toProcess",
    appliedAt: "2026-11-20",
    counts: { total: 1, pending: 1 },
    programs: [DRT("Pending")],
  },
  {
    permanentCode: "OLD3",
    lastName: "Ancien",
    firstName: "C",
    dossierStatus: "toProcess",
    appliedAt: "2026-10-01",
    counts: { total: 3, pending: 2 },
    programs: [MATH("Pending"), DRT("Pending"), INF("Refused")],
  },
  {
    permanentCode: "REF4",
    lastName: "Refuse",
    firstName: "D",
    dossierStatus: "refused",
    counts: { total: 1, pending: 0 },
    programs: [DRT("Refused")],
  },
  {
    permanentCode: "NON5",
    lastName: "Aucune",
    firstName: "E",
    dossierStatus: "none",
    counts: { total: 0, pending: 0 },
    programs: [],
  },
];

const codesInOrder = () =>
  screen
    .getAllByRole("row")
    .slice(1)
    .map((r) => within(r).getAllByRole("cell")[0].textContent);

const renderList = (state) => {
  getStudentsS.mockResolvedValue(STUDENTS);
  render(
    <MemoryRouter initialEntries={[{ pathname: "/employee/student/list", state }]}>
      <StudentsList user={{}} />
    </MemoryRouter>,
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

describe("Liste des étudiants — faculté et département", () => {
  it("filtre par faculté sur tous les programmes liés, candidatures comprises", async () => {
    renderList();
    await screen.findByText("OLD3");
    fireEvent.change(screen.getByLabelText("Faculté"), { target: { value: "Sciences" } });
    expect(codesInOrder()).toEqual(["OLD3", "ADM1"]);
    expect(screen.getByText("Tous (2)")).toBeInTheDocument();
    expect(screen.getByText("À traiter (1)")).toBeInTheDocument();
  });

  it("limite les départements proposés à la faculté choisie", async () => {
    renderList();
    await screen.findByText("OLD3");
    fireEvent.change(screen.getByLabelText("Faculté"), { target: { value: "Droit" } });
    const options = within(screen.getByLabelText("Département"))
      .getAllByRole("option")
      .map((o) => o.textContent);
    expect(options).toEqual(["Tous les départements", "Droit civil"]);
  });

  it("combine le département avec l'onglet de dossier", async () => {
    renderList({ filter: "toProcess" });
    await screen.findByText("OLD3");
    fireEvent.change(screen.getByLabelText("Département"), { target: { value: "Mathématiques" } });
    expect(codesInOrder()).toEqual(["OLD3"]);
  });

  it("oublie un département qui n'appartient pas à la nouvelle faculté", async () => {
    renderList();
    await screen.findByText("OLD3");
    fireEvent.change(screen.getByLabelText("Département"), { target: { value: "Informatique" } });
    fireEvent.change(screen.getByLabelText("Faculté"), { target: { value: "Droit" } });
    expect(screen.getByLabelText("Département")).toHaveValue("");
    expect(codesInOrder()).toEqual(["OLD3", "NEW2", "REF4"]);
  });

  it("affiche seulement les programmes en cours dans la colonne Programme(s)", async () => {
    renderList();
    await screen.findByText("OLD3");
    const row = screen.getByText("ADM1").closest("tr");
    expect(within(row).getByText("BAC-INF")).toBeInTheDocument();
    const old = screen.getByText("OLD3").closest("tr");
    expect(within(old).queryByText("CERT-MAT")).not.toBeInTheDocument();
  });
});
