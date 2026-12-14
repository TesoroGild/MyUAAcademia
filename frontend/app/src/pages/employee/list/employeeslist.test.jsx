import { render, screen, fireEvent, waitFor, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import EmployeesList from "./employeeslist";
import { getEmployeesS, suspendEmployeeS } from "../../../services/employee.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/employee.service", () => ({
  getEmployeesS: vi.fn(),
  suspendEmployeeS: vi.fn(),
  getAssignmentsS: vi.fn().mockResolvedValue({ success: true, assignments: [] }),
}));

// isOnDuty et hasAccess sont calculés par le back à partir des contrats ; userStatus (statut légal) ne joue aucun rôle
const EMPLOYEES = [
  {
    code: "E1",
    firstName: "Ana",
    lastName: "Alpha",
    userRole: "Professor",
    faculty: "Sciences",
    department: "Informatique",
    isOnDuty: true,
    hasAccess: true,
    isSuspended: false,
    userStatus: "WorkPermit",
  },
  {
    code: "E2",
    firstName: "Ben",
    lastName: "Beta",
    userRole: "Professor",
    faculty: "Sciences",
    department: "Informatique",
    isOnDuty: false,
    hasAccess: true,
    isSuspended: false,
    userStatus: "Citizen",
  },
  {
    code: "E3",
    firstName: "Cleo",
    lastName: "Gamma",
    userRole: "Director",
    faculty: "Administration",
    department: "Gestion",
    isOnDuty: true,
    hasAccess: false,
    isSuspended: true,
    userStatus: "Citizen",
  },
  {
    code: "E4",
    firstName: "Dan",
    lastName: "Delta",
    userRole: "Professor",
    faculty: "Sciences",
    department: "Physique",
    isOnDuty: false,
    hasAccess: false,
    isSuspended: false,
    userStatus: "Citizen",
  },
  {
    code: "ADM",
    firstName: "Admin",
    lastName: "Root",
    userRole: "Admin",
    department: null,
    isOnDuty: true,
    hasAccess: true,
    isSuspended: false,
  },
];

const renderPage = () =>
  render(
    <MemoryRouter>
      <EmployeesList user={{ userRole: "Admin" }} />
    </MemoryRouter>,
  );
const rowOf = (code) => screen.getByText(code).closest("tr");

beforeEach(() => {
  vi.clearAllMocks();
  getEmployeesS.mockResolvedValue(EMPLOYEES);
});

describe("Liste des employés — chargement refusé", () => {
  it("affiche le message du back au lieu d'une liste vide", async () => {
    getEmployeesS.mockResolvedValue({ success: false, status: 403, message: "Accès refusé." });
    renderPage();
    expect(await screen.findByRole("alert")).toHaveTextContent("Accès refusé.");
  });
});

describe("Liste des employés — affichage", () => {
  it("affiche tous les employés, sans section « en attente de validation »", async () => {
    renderPage();
    expect(await screen.findByText("Alpha")).toBeInTheDocument();
    expect(screen.getByText("Delta")).toBeInTheDocument();
    expect(screen.queryByText(/en attente de validation/)).not.toBeInTheDocument();
  });

  it("statut : En poste, Fin de contrat (grâce), Suspendu, Hors poste", async () => {
    renderPage();
    await screen.findByText("Alpha");
    expect(within(rowOf("E1")).getByText("En poste")).toBeInTheDocument();
    expect(within(rowOf("E2")).getByText("Fin de contrat")).toBeInTheDocument();
    expect(within(rowOf("E3")).getAllByText("Suspendu")).not.toHaveLength(0);
    expect(within(rowOf("E4")).getByText("Hors poste")).toBeInTheDocument();
    // L'admin n'a pas de contrat : ni « en poste » ni « fin de contrat »
    expect(within(rowOf("ADM")).getByText("Compte institutionnel")).toBeInTheDocument();
  });

  it("compteurs : en poste (non suspendus) et suspendus", async () => {
    renderPage();
    expect(await screen.findByText("1 en poste")).toBeInTheDocument();
    expect(screen.getByText("1 suspendu")).toBeInTheDocument();
  });

  it("départements de tous les employés, avec leur nombre", async () => {
    renderPage();
    expect(await screen.findByRole("button", { name: "Informatique (2)" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Physique (1)" })).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Gestion (1)" }));
    expect(screen.getByText("Gamma")).toBeInTheDocument();
    expect(screen.queryByText("Alpha")).not.toBeInTheDocument();
  });
});

describe("Liste des employés — tri et recherche", () => {
  const lastNames = () =>
    screen
      .getAllByRole("row")
      .slice(1)
      .map((r) => within(r).getAllByRole("cell")[1].textContent);

  it("triée par nom par défaut ; un clic sur l'en-tête inverse l'ordre", async () => {
    renderPage();
    await screen.findByText("Alpha");
    expect(lastNames()).toEqual(["Alpha", "Beta", "Delta", "Gamma", "Root"]);
    fireEvent.click(screen.getByRole("button", { name: /^Nom/ }));
    expect(lastNames()).toEqual(["Root", "Gamma", "Delta", "Beta", "Alpha"]);
  });

  it("tri par statut : en poste d'abord, l'admin à la fin", async () => {
    renderPage();
    await screen.findByText("Alpha");
    fireEvent.click(screen.getByRole("button", { name: /^Statut/ }));
    expect(lastNames()).toEqual(["Alpha", "Beta", "Delta", "Gamma", "Root"]);
  });

  it("recherche par code ou nom", async () => {
    renderPage();
    await screen.findByText("Alpha");
    fireEvent.change(screen.getByLabelText("Rechercher par code, nom ou courriel"), { target: { value: "gam" } });
    expect(lastNames()).toEqual(["Gamma"]);
  });
});

describe("Liste des employés — suspension", () => {
  it("suspendre demande une confirmation, puis met la ligne à jour", async () => {
    suspendEmployeeS.mockResolvedValue({ success: true, employee: { ...EMPLOYEES[0], isSuspended: true } });
    renderPage();
    fireEvent.click(await screen.findByLabelText("Suspendre E1"));
    expect(suspendEmployeeS).not.toHaveBeenCalled();
    fireEvent.click(await screen.findByRole("button", { name: "Suspendre" }));
    await waitFor(() => expect(suspendEmployeeS).toHaveBeenCalledWith("E1", true));
    expect(await within(rowOf("E1")).findAllByText("Suspendu")).not.toHaveLength(0);
  });

  it("réactiver se fait sans confirmation", async () => {
    suspendEmployeeS.mockResolvedValue({ success: true, employee: { ...EMPLOYEES[2], isSuspended: false } });
    renderPage();
    fireEvent.click(await screen.findByLabelText("Réactiver E3"));
    await waitFor(() => expect(suspendEmployeeS).toHaveBeenCalledWith("E3", false));
  });

  it("le compte admin ne peut pas être suspendu", async () => {
    renderPage();
    expect(await screen.findByLabelText("Suspendre ADM")).toBeDisabled();
  });

  it("affiche le refus du back", async () => {
    suspendEmployeeS.mockResolvedValue({
      success: false,
      status: 403,
      code: "FORBIDDEN_ROLE",
      message: "Un compte admin ne peut pas être suspendu.",
    });
    renderPage();
    fireEvent.click(await screen.findByLabelText("Suspendre E1"));
    fireEvent.click(await screen.findByRole("button", { name: "Suspendre" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("Un compte admin ne peut pas être suspendu.");
  });
});

describe("Liste des employés — panneau du contrat", () => {
  it("« Contrat » ouvre le panneau de l'employé, sans quitter la liste", async () => {
    renderPage();
    fireEvent.click(await screen.findByLabelText("Voir le contrat de E1"));
    expect(await screen.findByRole("complementary", { name: "Contrat de Ana Alpha" })).toBeInTheDocument();
    expect(screen.getByText("Alpha")).toBeInTheDocument();
  });
});

describe("Liste des employés — filtre par faculté", () => {
  it("garde les employés de la faculté et limite les départements proposés", async () => {
    renderPage();
    await screen.findByText("Alpha");
    fireEvent.change(screen.getByLabelText("Faculté"), { target: { value: "Sciences" } });
    expect(screen.getByText("Alpha")).toBeInTheDocument();
    expect(screen.getByText("Delta")).toBeInTheDocument();
    expect(screen.queryByText("Gamma")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /^Gestion/ })).not.toBeInTheDocument();
    expect(screen.getByText("3 résultats")).toBeInTheDocument();
  });

  it("oublie un département qui n'appartient pas à la nouvelle faculté", async () => {
    renderPage();
    fireEvent.click(await screen.findByRole("button", { name: "Gestion (1)" }));
    fireEvent.change(screen.getByLabelText("Faculté"), { target: { value: "Sciences" } });
    expect(screen.getByText("Alpha")).toBeInTheDocument();
    expect(screen.queryByText("Gamma")).not.toBeInTheDocument();
  });
});
