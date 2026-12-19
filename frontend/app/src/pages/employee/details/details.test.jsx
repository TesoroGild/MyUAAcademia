import { act, render, screen, fireEvent, waitFor } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { vi } from "vitest";
import EmployeeDetails from "./details";
import { getEmployeeS, getAssignmentsS } from "../../../services/employee.service";
import { updateUser } from "../../../services/profile.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/employee.service", () => ({ getEmployeeS: vi.fn(), getAssignmentsS: vi.fn() }));
vi.mock("../../../services/profile.service", () => ({ updateUser: vi.fn() }));

const PROF = {
  code: "DUPM123",
  firstName: "Marie",
  lastName: "Dupont",
  userRole: "Professor",
  phoneNumber: "+15145550123",
  birthDay: "1985-09-02",
  sexe: "F",
  userStatus: "WorkPermit",
  nationality: "Française",
  personalEmail: "marie@example.com",
  streetAddress: "1 rue X",
};
const ADMIN = { code: "ADM001", userRole: "Admin" };

const renderAs = (viewer, code = PROF.code) =>
  render(
    <MemoryRouter initialEntries={[`/employee/${code}`]}>
      <Routes>
        <Route path="/employee/:usercode" element={<EmployeeDetails user={viewer} />} />
      </Routes>
    </MemoryRouter>,
  );

beforeEach(() => {
  vi.clearAllMocks();
  getEmployeeS.mockResolvedValue(PROF);
  getAssignmentsS.mockResolvedValue({ success: true, assignments: [] });
});

describe("Profil employé — fiche introuvable", () => {
  it("affiche le message du back au lieu d'une fiche vide", async () => {
    getEmployeeS.mockResolvedValue({ success: false, status: 404, message: "Employé introuvable." });
    renderAs(ADMIN, "XXX999");
    expect(await screen.findByRole("alert")).toHaveTextContent("Employé introuvable.");
    expect(screen.queryByText("Modifier le profil")).not.toBeInTheDocument();
  });
});

describe("Profil employé — qui peut modifier", () => {
  it("l'admin voit « Modifier le profil »", async () => {
    renderAs(ADMIN);
    expect(await screen.findByText("Modifier le profil")).toBeInTheDocument();
  });

  it("l'admin sur sa propre fiche ne voit pas « Modifier mon mot de passe »", async () => {
    getEmployeeS.mockResolvedValue({ ...PROF, code: ADMIN.code, userRole: "Admin" });
    renderAs(ADMIN, ADMIN.code);
    expect(await screen.findByText("Modifier le profil")).toBeInTheDocument();
    expect(screen.queryByText("Modifier mon mot de passe")).not.toBeInTheDocument();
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
    // L'enregistrement est asynchrone et met la page à jour à son retour : on l'attend
    await act(async () => fireEvent.click(screen.getByText("Enregistrer les modifications")));
  };

  it("envoie l'identité et les coordonnées connues, sans mot de passe ni champ vide, puis met l'affichage à jour", async () => {
    updateUser.mockResolvedValue({
      success: true,
      employee: { ...PROF, lastName: "Dupond", professionalEmail: "marie.dupond@myua.ca" },
    });
    await openAndSave();
    await waitFor(() =>
      expect(updateUser).toHaveBeenCalledWith({
        code: "DUPM123",
        lastName: "Dupond",
        firstName: "Marie",
        birthDay: "1985-09-02",
        sexe: "F",
        legalStatus: "WorkPermit",
        phoneNumber: "+15145550123",
        nationality: "Française",
        personalEmail: "marie@example.com",
        streetAddress: "1 rue X",
      }),
    );
    expect(await screen.findByText("marie.dupond@myua.ca")).toBeInTheDocument();
    expect(screen.queryByText("Enregistrer les modifications")).not.toBeInTheDocument();
  });

  it("affiche le statut légal et le sexe en français", async () => {
    renderAs(ADMIN);
    expect(await screen.findByText("Permis de travail")).toBeInTheDocument();
    expect(screen.getByText("Féminin")).toBeInTheDocument();
  });

  it("affiche le message du back dans la fenêtre, sans la fermer", async () => {
    updateUser.mockResolvedValue({
      success: false,
      status: 400,
      message: "Numéro de téléphone invalide (format international, ex. +15145550123).",
    });
    await openAndSave();
    expect(await screen.findByText(/Numéro de téléphone invalide/)).toBeInTheDocument();
    expect(screen.getByText("Enregistrer les modifications")).toBeInTheDocument();
  });
});

describe("Profil employé — contrats", () => {
  const ASSIGNMENTS = [
    {
      empCode: "DUPM123",
      contractCode: "C2",
      jobTitle: "Professeure",
      grantedRole: "Professor",
      realStartingDate: "2026-09-01",
      realEndDate: null,
      status: "Active",
    },
    {
      empCode: "DUPM123",
      contractCode: "C1",
      jobTitle: "Chargée de cours",
      grantedRole: "Professor",
      realStartingDate: "2025-01-06",
      realEndDate: "2025-04-27",
      status: "Ended",
    },
  ];

  it("le personnel voit l'historique des contrats et le lien « Attribuer » pré-rempli", async () => {
    getAssignmentsS.mockResolvedValue({ success: true, assignments: ASSIGNMENTS });
    renderAs(ADMIN);
    expect(await screen.findByText("Professeure · Professeur")).toBeInTheDocument();
    expect(screen.getByText("En poste")).toBeInTheDocument();
    expect(screen.getByText("Terminé")).toBeInTheDocument();
    expect(screen.getByText("+ Attribuer un contrat")).toHaveAttribute(
      "href",
      "/employee/contracts/assign?emp=DUPM123",
    );
    expect(getAssignmentsS).toHaveBeenCalledWith("DUPM123");
  });

  it("sans contrat : l'employé n'a pas accès", async () => {
    renderAs(ADMIN);
    expect(await screen.findByText(/Aucun contrat attribué/)).toBeInTheDocument();
  });

  it("l'employé sur son propre profil ne voit pas la section (et rien n'est demandé au back)", async () => {
    renderAs({ code: PROF.code, userRole: "Professor" });
    await screen.findByText("Modifier mon mot de passe");
    expect(screen.queryByText("Contrats")).not.toBeInTheDocument();
    expect(getAssignmentsS).not.toHaveBeenCalled();
  });

  it("compte admin : compte institutionnel, pas de lien « Attribuer »", async () => {
    getEmployeeS.mockResolvedValue({ code: "ADM001", firstName: "Admin", lastName: "Root", userRole: "Admin" });
    renderAs(ADMIN, "ADM001");
    expect(await screen.findByText("Compte institutionnel : aucun contrat.")).toBeInTheDocument();
    expect(screen.queryByText("+ Attribuer un contrat")).not.toBeInTheDocument();
  });
});

describe("Profil employé — poste en cours", () => {
  const valueOf = (label) => screen.getByText(label).nextElementSibling;

  it("type de poste, date de prise de fonction lisible, contrat et statut", async () => {
    getEmployeeS.mockResolvedValue({
      ...PROF,
      job: "Professeure",
      faculty: "Sciences",
      department: "Informatique",
      dateOfTakingOffice: "2024-08-15",
      contracts: "CTR-001",
      typeOfOffer: "Permanent",
      typeOfEmployment: "FullTime",
      isOnDuty: true,
      hasAccess: true,
      isSuspended: false,
    });
    renderAs(ADMIN);
    expect(await screen.findByText("Professeure")).toBeInTheDocument();
    expect(valueOf("Type de poste")).toHaveTextContent("Permanent · Temps plein");
    expect(valueOf("Date de prise de fonction")).toHaveTextContent("15 août 2024");
    expect(valueOf("Contrat")).toHaveTextContent("CTR-001");
    expect(valueOf("Statut")).toHaveTextContent("En poste");
  });

  it("sans aucun poste : des tirets", async () => {
    getEmployeeS.mockResolvedValue({
      ...PROF,
      job: null,
      dateOfTakingOffice: null,
      typeOfOffer: null,
      contracts: null,
    });
    renderAs(ADMIN);
    await screen.findByText("Type de poste");
    expect(valueOf("Type de poste")).toHaveTextContent("—");
    expect(valueOf("Date de prise de fonction")).toHaveTextContent("—");
  });
});
