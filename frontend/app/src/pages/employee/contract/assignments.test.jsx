import { render, screen, fireEvent, waitFor, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import Assignments from "./assignments";
import { assignContractS, endAssignmentS, getAssignmentsS, getContractsS, getEmployeesS } from "../../../services/employee.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/employee.service", () => ({
  assignContractS: vi.fn(), endAssignmentS: vi.fn(), getAssignmentsS: vi.fn(), getContractsS: vi.fn(), getEmployeesS: vi.fn(),
}));

const ASSIGNMENTS = [
  { empCode: "E1", firstName: "Ana", lastName: "Alpha", contractCode: "C1", jobTitle: "Professeure", department: "Informatique",
    grantedRole: "Professor", realStartingDate: "2026-09-01", realEndDate: "2027-04-27", status: "Active" },
  { empCode: "E2", firstName: "Ben", lastName: "Beta", contractCode: "C2", jobTitle: "Chargé de cours", department: "Informatique",
    grantedRole: "Professor", realStartingDate: "2025-01-06", realEndDate: "2025-04-27", status: "Ended" },
];
const EMPLOYEES = [
  { code: "E1", firstName: "Ana", lastName: "Alpha", userRole: "Professor" },
  { code: "E3", firstName: "Cleo", lastName: "Gamma", userRole: "Director" },
  { code: "ADM", firstName: "Admin", lastName: "Root", userRole: "Admin" },
];
const CONTRACTS = [{ code: "C9", jobTitle: "Directrice", department: "Gestion", grantedRole: "Director", baseSalary: "95000" }];

const renderPage = (url = "/employee/contracts/assignments") =>
  render(<MemoryRouter initialEntries={[url]}><Assignments user={{ userRole: "Admin" }} /></MemoryRouter>);
const rowOf = (code) => screen.getByText(code).closest("tr");

beforeEach(() => {
  vi.clearAllMocks();
  getAssignmentsS.mockResolvedValue({ success: true, assignments: ASSIGNMENTS });
  getEmployeesS.mockResolvedValue(EMPLOYEES);
  getContractsS.mockResolvedValue({ success: true, contracts: CONTRACTS });
});

describe("Attributions — liste", () => {
  it("affiche chaque attribution avec son rôle, sa période et son statut", async () => {
    renderPage();
    expect(await screen.findByText("Ana Alpha")).toBeInTheDocument();
    expect(within(rowOf("E1")).getByText("En poste")).toBeInTheDocument();
    expect(within(rowOf("E2")).getByText("Terminé")).toBeInTheDocument();
    expect(within(rowOf("E1")).getAllByText("Professeur")).not.toHaveLength(0);
  });

  it("filtre par statut", async () => {
    renderPage();
    await screen.findByText("Ana Alpha");
    fireEvent.click(screen.getByRole("button", { name: "Terminées" }));
    expect(screen.queryByText("Ana Alpha")).not.toBeInTheDocument();
    expect(screen.getByText("Ben Beta")).toBeInTheDocument();
  });

  it("« Terminer » seulement pour une attribution en cours ou à venir", async () => {
    renderPage();
    await screen.findByText("Ana Alpha");
    expect(within(rowOf("E1")).getByText("Terminer")).toBeInTheDocument();
    expect(within(rowOf("E2")).queryByText("Terminer")).not.toBeInTheDocument();
  });
});

describe("Attributions — attribuer", () => {
  it("le compte admin n'est pas proposé ; le salaire du poste est pré-rempli", async () => {
    renderPage();
    fireEvent.click(await screen.findByText("Attribuer un contrat"));
    const employees = within(screen.getByLabelText(/^Employé/)).getAllByRole("option").map((o) => o.value);
    expect(employees).not.toContain("ADM");
    fireEvent.change(screen.getByLabelText(/^Poste/), { target: { value: "C9" } });
    expect(screen.getByLabelText(/^Salaire/)).toHaveValue(95000);
  });

  it("?emp= pré-sélectionne l'employé et ouvre la fenêtre (lien depuis la fiche)", async () => {
    renderPage("/employee/contracts/assignments?emp=E3");
    expect(await screen.findByLabelText(/^Employé/)).toHaveValue("E3");
  });

  it("envoie l'attribution (fin vide = sans fin) et l'ajoute à la liste", async () => {
    assignContractS.mockResolvedValue({ success: true, assignment: {
      empCode: "E3", firstName: "Cleo", lastName: "Gamma", contractCode: "C9", jobTitle: "Directrice",
      grantedRole: "Director", realStartingDate: "2027-01-05", realEndDate: null, status: "Upcoming",
    } });
    renderPage("/employee/contracts/assignments?emp=E3");
    fireEvent.change(await screen.findByLabelText(/^Poste/), { target: { value: "C9" } });
    fireEvent.change(screen.getByLabelText(/^Début réel/), { target: { value: "2027-01-05" } });
    fireEvent.click(screen.getByRole("button", { name: "Attribuer" }));
    await waitFor(() => expect(assignContractS).toHaveBeenCalledWith("E3", {
      contractCode: "C9", realStartingDate: "2027-01-05", realEndDate: undefined, realSalary: "95000",
    }));
    expect(await screen.findByText("Contrat attribué à Cleo Gamma.")).toBeInTheDocument();
    expect(within(rowOf("E3")).getByText("À venir")).toBeInTheDocument();
  });

  it("chevauchement : le message du back s'affiche dans la fenêtre", async () => {
    assignContractS.mockResolvedValue({ success: false, status: 409, code: "CONTRACT_OVERLAP",
      message: "Ce contrat chevauche le contrat C1 (du 1 septembre 2026 au 27 avril 2027)." });
    renderPage("/employee/contracts/assignments?emp=E3");
    fireEvent.change(await screen.findByLabelText(/^Poste/), { target: { value: "C9" } });
    fireEvent.change(screen.getByLabelText(/^Début réel/), { target: { value: "2027-01-05" } });
    fireEvent.click(screen.getByRole("button", { name: "Attribuer" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("chevauche le contrat C1");
    expect(screen.getByRole("dialog")).toBeInTheDocument();
  });
});

describe("Attributions — terminer", () => {
  it("envoie la date choisie et met la ligne à jour", async () => {
    endAssignmentS.mockResolvedValue({ success: true, assignment: { ...ASSIGNMENTS[0], realEndDate: "2027-01-31", status: "Active" } });
    renderPage();
    fireEvent.click(await screen.findByLabelText("Terminer C1 de E1"));
    fireEvent.change(screen.getByLabelText(/^Date de fin réelle/), { target: { value: "2027-01-31" } });
    fireEvent.click(screen.getByRole("button", { name: "Terminer le contrat" }));
    await waitFor(() => expect(endAssignmentS).toHaveBeenCalledWith("E1", "C1", "2027-01-31"));
    expect(await screen.findByText(/Contrat de Ana Alpha terminé au 31 janv/)).toBeInTheDocument();
  });

  it("affiche le refus du back", async () => {
    endAssignmentS.mockResolvedValue({ success: false, status: 400, message: "La date de fin ne peut pas dépasser la fin prévue." });
    renderPage();
    fireEvent.click(await screen.findByLabelText("Terminer C1 de E1"));
    fireEvent.click(screen.getByRole("button", { name: "Terminer le contrat" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("ne peut pas dépasser");
  });
});
