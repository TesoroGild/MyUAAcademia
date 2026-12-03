import { render, screen, fireEvent } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import EmployeesList from "./employeeslist";
import { getEmployeesS } from "../../../services/employee.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/employee.service", () => ({ getEmployeesS: vi.fn(), activeEmployeeAccountS: vi.fn() }));

// userStatus est le statut légal (texte) : il ne doit jouer aucun rôle dans le filtre des départements
const EMPLOYEES = [
  { code: "E1", firstName: "Ana",  lastName: "Alpha", department: "Informatique", isValidated: true,  userStatus: "WorkPermit" },
  { code: "E2", firstName: "Ben",  lastName: "Beta",  department: "Informatique", isValidated: true,  userStatus: "Citizen" },
  { code: "E3", firstName: "Cleo", lastName: "Gamma", department: "Gestion",      isValidated: true,  userStatus: "PermanentResident" },
  { code: "E4", firstName: "Dan",  lastName: "Delta", department: "Physique",     isValidated: false, userStatus: "Citizen" },
];

const renderPage = () => render(<MemoryRouter><EmployeesList user={{ userRole: "Admin" }} /></MemoryRouter>);

describe("Liste des employés — filtre par département", () => {
  beforeEach(() => getEmployeesS.mockResolvedValue(EMPLOYEES));

  it("propose les départements des employés validés, avec leur nombre", async () => {
    renderPage();
    expect(await screen.findByRole("button", { name: "Informatique (2)" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Gestion (1)" })).toBeInTheDocument();
    // Un département sans employé validé n'a pas de bouton
    expect(screen.queryByRole("button", { name: /Physique/ })).not.toBeInTheDocument();
  });

  it("filtre la table sur le département choisi", async () => {
    renderPage();
    fireEvent.click(await screen.findByRole("button", { name: "Gestion (1)" }));
    expect(screen.getByText(/Gamma/)).toBeInTheDocument();
    expect(screen.queryByText(/Alpha/)).not.toBeInTheDocument();
  });
});
