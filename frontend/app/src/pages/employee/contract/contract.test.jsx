import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import ContractCreate from "./contract";
import { createContractS, getContractsS, getAssignmentsS } from "../../../services/employee.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/employee.service", () => ({
  createContractS: vi.fn(),
  getContractsS: vi.fn(),
  getAssignmentsS: vi.fn(),
}));

const POSTE = {
  code: "C1",
  jobTitle: "Professeure — Informatique",
  grantedRole: "Professor",
  typeOfEmployment: "FullTime",
  typeOfOffer: "Permanent",
  workShift: "Day",
  startingDate: "2026-01-01",
  endingDate: null,
};

const renderPage = () => {
  const view = render(
    <MemoryRouter>
      <ContractCreate user={{ userRole: "Admin" }} />
    </MemoryRouter>,
  );
  const field = (name) => view.container.querySelector(`[name="${name}"]`);
  return { ...view, field };
};

beforeEach(() => {
  vi.clearAllMocks();
  getContractsS.mockResolvedValue({ success: true, contracts: [POSTE] });
  getAssignmentsS.mockResolvedValue({
    success: true,
    assignments: [
      {
        empCode: "E1",
        firstName: "Ana",
        lastName: "Alpha",
        contractCode: "C1",
        realStartingDate: "2026-09-01",
        realEndDate: null,
        status: "Active",
      },
      {
        empCode: "E9",
        firstName: "Zed",
        lastName: "Other",
        contractCode: "C2",
        realStartingDate: "2026-09-01",
        realEndDate: null,
        status: "Active",
      },
    ],
  });
});

describe("Postes — affichage", () => {
  it("affiche le rôle donné et les libellés français des enums", async () => {
    renderPage();
    expect(await screen.findByText("Professeur")).toBeInTheDocument();
    expect(screen.getByText("Temps plein")).toBeInTheDocument();
    expect(screen.getByText("Ouvert")).toBeInTheDocument();
  });

  it("le rôle donné ne propose ni Admin ni Étudiant", async () => {
    const { field } = renderPage();
    fireEvent.click(await screen.findByText("Nouveau poste"));
    const options = [...field("GrantedRole").options].map((o) => o.value).filter(Boolean);
    expect(options).toEqual(["Professor", "Director", "Secretary", "Cashier"]);
  });
});

describe("Postes — titulaires", () => {
  it("le détail d'un poste liste les employés qui l'occupent, avec leur statut", async () => {
    renderPage();
    fireEvent.click(await screen.findByText("Professeure — Informatique"));
    expect(await screen.findByText("Titulaires")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Ana Alpha" })).toHaveAttribute("href", "/employee/E1");
    expect(screen.queryByText("Zed Other")).not.toBeInTheDocument();
    expect(screen.getByText("En poste")).toBeInTheDocument();
  });
});

describe("Postes — création", () => {
  it("envoie les valeurs des enums du back et le rôle donné, sans date de fermeture vide", async () => {
    createContractS.mockResolvedValue({ success: true });
    const { field } = renderPage();
    fireEvent.click(await screen.findByText("Nouveau poste"));
    fireEvent.change(field("JobTitle"), { target: { value: "Chargé de cours" } });
    fireEvent.change(field("GrantedRole"), { target: { value: "Professor" } });
    fireEvent.change(field("TypeOfEmployment"), { target: { value: "PartTime" } });
    fireEvent.change(field("TypeOfOffer"), { target: { value: "Temporary" } });
    fireEvent.change(field("StartingDate"), { target: { value: "2027-01-05" } });
    fireEvent.change(field("WorkShift"), { target: { value: "Evening" } });
    fireEvent.click(screen.getByText("Créer le poste"));

    await waitFor(() =>
      expect(createContractS).toHaveBeenCalledWith(
        expect.objectContaining({
          JobTitle: "Chargé de cours",
          GrantedRole: "Professor",
          TypeOfEmployment: "PartTime",
          TypeOfOffer: "Temporary",
          WorkShift: "Evening",
          StartingDate: "2027-01-05",
          EndingDate: null,
        }),
      ),
    );
  });

  it("affiche le refus du back", async () => {
    createContractS.mockResolvedValue({ success: false, status: 400, message: "Le rôle donné est obligatoire." });
    const { field } = renderPage();
    fireEvent.click(await screen.findByText("Nouveau poste"));
    fireEvent.change(field("JobTitle"), { target: { value: "X" } });
    fireEvent.change(field("GrantedRole"), { target: { value: "Director" } });
    fireEvent.change(field("TypeOfEmployment"), { target: { value: "FullTime" } });
    fireEvent.change(field("TypeOfOffer"), { target: { value: "Permanent" } });
    fireEvent.change(field("StartingDate"), { target: { value: "2027-01-05" } });
    fireEvent.change(field("WorkShift"), { target: { value: "Day" } });
    fireEvent.click(screen.getByText("Créer le poste"));
    expect(await screen.findByText("Le rôle donné est obligatoire.")).toBeInTheDocument();
  });
});
