import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import EmployeeContractPanel from "./EmployeeContractPanel";
import { getAssignmentsS, endAssignmentS } from "../services/employee.service";

vi.mock("../services/employee.service", () => ({ getAssignmentsS: vi.fn(), endAssignmentS: vi.fn() }));

const EMP = { code: "E1", firstName: "Ana", lastName: "Alpha", userRole: "Professor" };
const CURRENT = {
  empCode: "E1",
  firstName: "Ana",
  lastName: "Alpha",
  contractCode: "C100",
  jobTitle: "Professeure",
  grantedRole: "Professor",
  department: "Informatique",
  realStartingDate: "2026-09-01",
  realEndDate: "2027-04-27",
  realSalary: "80000",
  status: "Active",
};
const NEXT = {
  ...CURRENT,
  contractCode: "C200",
  jobTitle: "Directrice",
  grantedRole: "Director",
  realStartingDate: "2027-05-01",
  realEndDate: null,
  status: "Upcoming",
};

const renderPanel = (employee = EMP, onChanged = vi.fn()) =>
  render(
    <MemoryRouter>
      <EmployeeContractPanel employee={employee} onClose={vi.fn()} onChanged={onChanged} />
    </MemoryRouter>,
  );

beforeEach(() => vi.clearAllMocks());

describe("Panneau « Voir le contrat »", () => {
  it("affiche le contrat en cours et le prochain, avec les liens", async () => {
    getAssignmentsS.mockResolvedValue({ success: true, assignments: [NEXT, CURRENT] });
    renderPanel();
    expect(await screen.findByText("Contrat en cours")).toBeInTheDocument();
    expect(screen.getByText("Professeure (C100)")).toBeInTheDocument();
    expect(screen.getByText("Prochain contrat")).toBeInTheDocument();
    expect(screen.getByText("Directrice (C200)")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Attribuer un contrat" })).toHaveAttribute(
      "href",
      "/employee/contracts/assign?emp=E1",
    );
    expect(screen.getByRole("link", { name: /Voir la fiche/ })).toHaveAttribute("href", "/employee/E1");
    expect(getAssignmentsS).toHaveBeenCalledWith("E1");
  });

  it("sans contrat en cours : l'employé n'a pas accès", async () => {
    getAssignmentsS.mockResolvedValue({ success: true, assignments: [] });
    renderPanel();
    expect(await screen.findByText(/Aucun contrat en cours/)).toBeInTheDocument();
  });

  it("terminer le contrat recharge le panneau et prévient la liste", async () => {
    getAssignmentsS.mockResolvedValue({ success: true, assignments: [CURRENT] });
    endAssignmentS.mockResolvedValue({ success: true, assignment: { ...CURRENT, realEndDate: "2027-01-31" } });
    const onChanged = vi.fn();
    renderPanel(EMP, onChanged);
    fireEvent.click(await screen.findByRole("button", { name: "Terminer le contrat" }));
    fireEvent.change(screen.getByLabelText(/^Date de fin réelle/), { target: { value: "2027-01-31" } });
    fireEvent.click(screen.getAllByRole("button", { name: "Terminer le contrat" }).at(-1));
    await waitFor(() => expect(endAssignmentS).toHaveBeenCalledWith("E1", "C100", "2027-01-31"));
    await waitFor(() => expect(onChanged).toHaveBeenCalled());
    expect(getAssignmentsS).toHaveBeenCalledTimes(2);
  });

  it("compte admin : compte institutionnel, rien n'est demandé au back", async () => {
    renderPanel({ code: "ADM", firstName: "Admin", lastName: "Root", userRole: "Admin" });
    expect(await screen.findByText("Compte institutionnel : aucun contrat.")).toBeInTheDocument();
    expect(getAssignmentsS).not.toHaveBeenCalled();
    expect(screen.queryByRole("link", { name: "Attribuer un contrat" })).not.toBeInTheDocument();
  });
});
