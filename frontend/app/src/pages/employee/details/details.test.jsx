import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { vi } from "vitest";
import EmployeeDetails from "./details";
import { getEmployeeS } from "../../../services/employee.service";
import { updateUser } from "../../../services/profile.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/employee.service", () => ({ getEmployeeS: vi.fn() }));
vi.mock("../../../services/profile.service", () => ({ updateUser: vi.fn() }));

const PROF = {
  code: "DUPM123", firstName: "Marie", lastName: "Dupont", userRole: "Professor", phoneNumber: "+15145550123",
  birthDay: "1985-09-02", sexe: "F", userStatus: "WorkPermit",
  nationality: "Française", personalEmail: "marie@example.com", streetAddress: "1 rue X"
};
const ADMIN = { code: "ADM001", userRole: "Admin" };

const renderAs = (viewer, code = PROF.code) =>
  render(
    <MemoryRouter initialEntries={[`/employee/${code}`]}>
      <Routes>
        <Route path="/employee/:usercode" element={<EmployeeDetails user={viewer} />} />
      </Routes>
    </MemoryRouter>
  );

beforeEach(() => {
  vi.clearAllMocks();
  getEmployeeS.mockResolvedValue(PROF);
});

describe("Profil employé — qui peut modifier", () => {
  it("l'admin voit « Modifier le profil »", async () => {
    renderAs(ADMIN);
    expect(await screen.findByText("Modifier le profil")).toBeInTheDocument();
  });

  it("l'employé sur son propre profil ne peut pas le modifier, mais peut changer son mot de passe", async () => {
    renderAs({ code: PROF.code, userRole: "Professor" });
    expect(await screen.findByText("Modifier mon mot de passe")).toHaveAttribute("href", "/resetpwd?role=employee");
    expect(screen.queryByText("Modifier le profil")).not.toBeInTheDocument();
  });

  it("la direction voit le profil sans pouvoir le modifier", async () => {
    renderAs({ code: "DIR001", userRole: "Director" });
    await screen.findAllByText("Dupont");
    expect(screen.queryByText("Modifier le profil")).not.toBeInTheDocument();
    expect(screen.queryByText("Modifier mon mot de passe")).not.toBeInTheDocument();
  });
});

describe("Profil employé — enregistrement par l'admin", () => {
  const openAndSave = async () => {
    renderAs(ADMIN);
    fireEvent.click(await screen.findByText("Modifier le profil"));
    fireEvent.change(screen.getByLabelText(/^Nom/), { target: { value: "Dupond" } });
    fireEvent.click(screen.getByText("Enregistrer les modifications"));
  };

  it("envoie l'identité et les coordonnées connues, sans mot de passe ni champ vide, puis met l'affichage à jour", async () => {
    updateUser.mockResolvedValue({ success: true, employee: { ...PROF, lastName: "Dupond", professionalEmail: "marie.dupond@myua.ca" } });
    await openAndSave();
    await waitFor(() => expect(updateUser).toHaveBeenCalledWith({
      code: "DUPM123", lastName: "Dupond", firstName: "Marie", birthDay: "1985-09-02", sexe: "F",
      legalStatus: "WorkPermit", phoneNumber: "+15145550123",
      nationality: "Française", personalEmail: "marie@example.com", streetAddress: "1 rue X",
    }));
    expect(await screen.findByText("marie.dupond@myua.ca")).toBeInTheDocument();
    expect(screen.queryByText("Enregistrer les modifications")).not.toBeInTheDocument();
  });

  it("affiche le statut légal et le sexe en français", async () => {
    renderAs(ADMIN);
    expect(await screen.findByText("Permis de travail")).toBeInTheDocument();
    expect(screen.getByText("Féminin")).toBeInTheDocument();
  });

  it("affiche le message du back dans la fenêtre, sans la fermer", async () => {
    updateUser.mockResolvedValue({ success: false, status: 400, message: "Numéro de téléphone invalide (format international, ex. +15145550123)." });
    await openAndSave();
    expect(await screen.findByText(/Numéro de téléphone invalide/)).toBeInTheDocument();
    expect(screen.getByText("Enregistrer les modifications")).toBeInTheDocument();
  });
});
