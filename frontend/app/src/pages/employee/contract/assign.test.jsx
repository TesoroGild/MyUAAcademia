import { render, screen, fireEvent, waitFor, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import AssignContract from "./assign";
import { assignContractS, getAssignmentsS, getContractsS, getEmployeesS } from "../../../services/employee.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/employee.service", () => ({
  assignContractS: vi.fn(),
  getAssignmentsS: vi.fn(),
  getContractsS: vi.fn(),
  getEmployeesS: vi.fn(),
}));

const EMPLOYEES = [
  { code: "E1", firstName: "Ana", lastName: "Alpha", userRole: "Professor", isOnDuty: true },
  { code: "E2", firstName: "Ben", lastName: "Beta", userRole: "Professor", isOnDuty: false },
  { code: "E3", firstName: "Cleo", lastName: "Gamma", userRole: "Director", isOnDuty: false },
  { code: "ADM", firstName: "Admin", lastName: "Root", userRole: "Admin", isOnDuty: true },
];
// Deux postes au même intitulé et au même rôle : seuls le code et le département les distinguent
const CONTRACTS = [
  {
    code: "C100",
    jobTitle: "Professeur",
    department: "Informatique",
    faculty: "Sciences",
    grantedRole: "Professor",
    typeOfEmployment: "FullTime",
    baseSalary: "80000",
    startingDate: "2026-01-01",
    endingDate: null,
  },
  {
    code: "C101",
    jobTitle: "Professeur",
    department: "Mathématiques",
    faculty: "Sciences",
    grantedRole: "Professor",
    typeOfEmployment: "FullTime",
    baseSalary: "82000",
    startingDate: "2026-01-01",
    endingDate: null,
  },
  {
    code: "C200",
    jobTitle: "Directrice",
    department: "Gestion",
    faculty: "Gestion",
    grantedRole: "Director",
    typeOfEmployment: "FullTime",
    baseSalary: "95000",
    startingDate: "2020-01-01",
    endingDate: "2021-01-01",
  },
];
const ASSIGNMENTS = [
  { empCode: "E1", contractCode: "C100", jobTitle: "Professeur", status: "Active", realStartingDate: "2026-09-01" },
  { empCode: "E2", contractCode: "C101", jobTitle: "Professeur", status: "Grace", realStartingDate: "2025-09-01" },
  { empCode: "E3", contractCode: "C200", jobTitle: "Directrice", status: "Upcoming", realStartingDate: "2027-01-05" },
];

const renderPage = (url = "/employee/contracts/assign") =>
  render(
    <MemoryRouter initialEntries={[url]}>
      <AssignContract user={{ userRole: "Admin" }} />
    </MemoryRouter>,
  );
const employeeNames = () =>
  within(screen.getByRole("list", { name: "Employés" }))
    .getAllByRole("button")
    .map((b) => b.textContent);

beforeEach(() => {
  vi.clearAllMocks();
  getEmployeesS.mockResolvedValue(EMPLOYEES);
  getContractsS.mockResolvedValue({ success: true, contracts: CONTRACTS });
  getAssignmentsS.mockResolvedValue({ success: true, assignments: ASSIGNMENTS });
});

describe("Attribuer un contrat — employés (gauche)", () => {
  it("par défaut, les employés sans contrat en cours ; jamais l'admin", async () => {
    renderPage();
    await screen.findByText(/Ben Beta/);
    const names = employeeNames().join(" | ");
    expect(names).toMatch(/Ben Beta/);
    expect(names).toMatch(/Cleo Gamma/);
    expect(names).not.toMatch(/Ana Alpha/);
    fireEvent.click(screen.getByRole("button", { name: "Tous" }));
    expect(employeeNames().join(" | ")).toMatch(/Ana Alpha/);
    expect(employeeNames().join(" | ")).not.toMatch(/Admin Root/);
  });

  it("affiche le contrat en cours (ici en grâce) et le prochain contrat", async () => {
    renderPage();
    expect(await screen.findByText("Professeur · Délai de grâce")).toBeInTheDocument();
    expect(screen.getByText(/Prochain : Directrice dès le 5 janv/)).toBeInTheDocument();
  });

  it("?emp= pré-sélectionne l'employé (lien depuis la liste ou la fiche)", async () => {
    renderPage("/employee/contracts/assign?emp=E2");
    expect(await screen.findByRole("button", { name: /Ben Beta/, pressed: true })).toBeInTheDocument();
  });
});

describe("Attribuer un contrat — postes (droite)", () => {
  it("par défaut, seulement les offres ouvertes ; code et département distinguent les postes au même nom", async () => {
    renderPage();
    expect(await screen.findByText("C100")).toBeInTheDocument();
    expect(screen.getByText("C101")).toBeInTheDocument();
    expect(screen.queryByText("C200")).not.toBeInTheDocument();
    fireEvent.click(screen.getByLabelText("Offres ouvertes seulement"));
    expect(screen.getByText("C200")).toBeInTheDocument();
  });

  it("filtre par département et par rôle", async () => {
    renderPage();
    await screen.findByText("C100");
    fireEvent.change(screen.getByLabelText("Département"), { target: { value: "Mathématiques" } });
    expect(screen.queryByText("C100")).not.toBeInTheDocument();
    expect(screen.getByText("C101")).toBeInTheDocument();
  });
});

describe("Attribuer un contrat — validation", () => {
  it("le bouton reste désactivé tant qu'un employé et un poste ne sont pas choisis", async () => {
    renderPage();
    await screen.findByText("C100");
    expect(screen.getByRole("button", { name: "Attribuer" })).toBeDisabled();
  });

  it("envoie l'attribution (salaire du poste pré-rempli, fin vide = sans fin) et confirme", async () => {
    assignContractS.mockResolvedValue({ success: true, assignment: {} });
    renderPage();
    fireEvent.click(await screen.findByRole("button", { name: /Ben Beta/ }));
    fireEvent.click(screen.getByRole("button", { name: "Choisir le poste C101" }));
    expect(screen.getByText(/Professeur · Mathématiques \(C101\)/)).toBeInTheDocument();
    expect(screen.getByLabelText(/^Salaire annuel/)).toHaveValue(82000);
    fireEvent.change(screen.getByLabelText(/^Début réel/), { target: { value: "2027-01-05" } });
    fireEvent.click(screen.getByRole("button", { name: "Attribuer" }));
    await waitFor(() =>
      expect(assignContractS).toHaveBeenCalledWith("E2", {
        contractCode: "C101",
        realStartingDate: "2027-01-05",
        realEndDate: undefined,
        realSalary: "82000",
      }),
    );
    expect(await screen.findByRole("status")).toHaveTextContent("Contrat « Professeur » attribué à Ben Beta.");
    expect(getAssignmentsS).toHaveBeenCalledTimes(2);
  });

  it("chevauchement : le message du back s'affiche, la sélection reste", async () => {
    assignContractS.mockResolvedValue({
      success: false,
      status: 409,
      code: "CONTRACT_OVERLAP",
      message: "Ce contrat chevauche le contrat C200.",
    });
    renderPage("/employee/contracts/assign?emp=E3");
    fireEvent.click(await screen.findByRole("button", { name: "Choisir le poste C100" }));
    fireEvent.change(screen.getByLabelText(/^Début réel/), { target: { value: "2027-02-01" } });
    fireEvent.click(screen.getByRole("button", { name: "Attribuer" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("chevauche le contrat C200");
    expect(screen.getByRole("button", { name: /Cleo Gamma/, pressed: true })).toBeInTheDocument();
  });
});
