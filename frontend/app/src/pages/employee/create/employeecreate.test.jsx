import { render, screen, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import EmployeeCreate from "./employeecreate";
import { LEGAL_STATUS_OPTIONS } from "../../../utils/identity.util";

vi.mock("../../../services/employee.service", () => ({
  createEmployee: vi.fn(),
  getContractsS: vi.fn().mockResolvedValue([]),
}));

const statusSelect = () => within(screen.getByText("Statut").closest("div")).getByRole("combobox");

describe("Créer un employé — statut légal", () => {
  it("propose exactement les valeurs de l'enum LegalStatus du back", async () => {
    render(
      <MemoryRouter>
        <EmployeeCreate />
      </MemoryRouter>,
    );
    await screen.findByText("Créer un employé");

    const values = within(statusSelect())
      .getAllByRole("option")
      .map((o) => o.value)
      .filter(Boolean); // « Sélectionner » (valeur vide) n'est pas un statut
    expect(values).toEqual(LEGAL_STATUS_OPTIONS.map((o) => o.value));
  });

  it("« Citoyen canadien » envoie Citizen, et plus « canadian »", async () => {
    render(
      <MemoryRouter>
        <EmployeeCreate />
      </MemoryRouter>,
    );
    await screen.findByText("Créer un employé");

    expect(within(statusSelect()).getByRole("option", { name: "Citoyen canadien" })).toHaveValue("Citizen");
    expect(statusSelect().querySelector('option[value="canadian"]')).toBeNull();
  });
});
