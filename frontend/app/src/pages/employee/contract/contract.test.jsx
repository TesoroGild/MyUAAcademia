import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import ContractCreate from "./contract";
import { createContractS, getContractsS } from "../../../services/employee.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/employee.service", () => ({ createContractS: vi.fn(), getContractsS: vi.fn() }));

const POSTE = {
  code: "C1", jobTitle: "Professeure — Informatique", grantedRole: "Professor", typeOfEmployment: "FullTime",
  typeOfOffer: "Permanent", workShift: "Day", startingDate: "2026-01-01", endingDate: null,
};

const renderPage = () => {
  const view = render(<MemoryRouter><ContractCreate user={{ userRole: "Admin" }} /></MemoryRouter>);
  const field = (name) => view.container.querySelector(`[name="${name}"]`);
  return { ...view, field };
};

beforeEach(() => {
  vi.clearAllMocks();
  getContractsS.mockResolvedValue({ success: true, contracts: [POSTE] });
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

    await waitFor(() => expect(createContractS).toHaveBeenCalledWith(expect.objectContaining({
      JobTitle: "Chargé de cours", GrantedRole: "Professor", TypeOfEmployment: "PartTime",
      TypeOfOffer: "Temporary", WorkShift: "Evening", StartingDate: "2027-01-05", EndingDate: null,
    })));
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
