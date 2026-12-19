import { render, screen, fireEvent, waitFor, within } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { vi } from "vitest";
import EmployeesList from "./employeeslist";
import { getEmployeesS, suspendEmployeeS } from "../../../services/employee.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/employee.service", () => ({
  getEmployeesS: vi.fn(),
  suspendEmployeeS: vi.fn(),
  getAssignmentsS: vi.fn().mockResolvedValue({ success: true, assignments: [] }),
}));

// isOnDuty et hasAccess sont calculés par le back à partir des contrats ; le poste vient du contrat en cours.
// E1 en poste, E2 fin de contrat (grâce), E3 suspendu, E4 hors poste, DEMO compte démo, ADM sans poste (null partout)
const job = (over) => ({
  job: "Professeur",
  typeOfOffer: "Permanent",
  typeOfEmployment: "FullTime",
  dateOfTakingOffice: "2024-08-15",
  isDemo: false,
  isSuspended: false,
  ...over,
});
const EMPLOYEES = [
  job({
    code: "E1",
    firstName: "Ana",
    lastName: "Alpha",
    userRole: "Professor",
    faculty: "Sciences",
    department: "Informatique",
    isOnDuty: true,
    hasAccess: true,
    phoneNumber: "+33612345678",
    professionalEmail: "ana@myua.ca",
  }),
  job({
    code: "E2",
    firstName: "Ben",
    lastName: "Beta",
    userRole: "Professor",
    faculty: "Sciences",
    department: "Informatique",
    isOnDuty: false,
    hasAccess: true,
    typeOfOffer: "FixedTerm",
    typeOfEmployment: "PartTime",
    dateOfTakingOffice: "2025-01-06",
  }),
  job({
    code: "E3",
    firstName: "Cleo",
    lastName: "Gamma",
    userRole: "Director",
    job: "Directrice",
    faculty: "Administration",
    department: "Gestion",
    isOnDuty: true,
    hasAccess: false,
    isSuspended: true,
  }),
  job({
    code: "E4",
    firstName: "Dan",
    lastName: "Delta",
    userRole: "Professor",
    faculty: "Sciences",
    department: "Physique",
    isOnDuty: false,
    hasAccess: false,
  }),
  job({
    code: "DEMO-PRO-001",
    firstName: "Démo",
    lastName: "Prof",
    userRole: "Professor",
    faculty: "Sciences",
    department: "Informatique",
    isOnDuty: true,
    hasAccess: true,
    isDemo: true,
  }),
  {
    code: "ADM",
    firstName: "Admin",
    lastName: "Root",
    userRole: "Admin",
    isOnDuty: true,
    hasAccess: true,
    isSuspended: false,
    isDemo: false,
    job: null,
    department: null,
    faculty: null,
    dateOfTakingOffice: null,
    typeOfOffer: null,
    typeOfEmployment: null,
  },
];

const renderPage = () =>
  render(
    <MemoryRouter>
      <EmployeesList user={{ userRole: "Admin" }} />
    </MemoryRouter>,
  );
const cardOf = (code) => screen.getByText(code).closest("article");
const names = () => screen.getAllByRole("article").map((a) => a.getAttribute("aria-label"));
const openMenuOf = (code) => fireEvent.click(screen.getByLabelText(`Actions pour ${code}`));
const setStatus = (value) => fireEvent.change(screen.getByLabelText("Statut"), { target: { value } });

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

describe("Liste des employés — cartes", () => {
  it("par défaut : les comptes actifs seulement, sans les comptes démo", async () => {
    renderPage();
    await screen.findByText("E1");
    expect(names()).toEqual(["Ana Alpha", "Ben Beta", "Admin Root"]);
  });

  it("une carte : statut, poste | département, type d'offre · temps de travail, coordonnées, date d'arrivée", async () => {
    renderPage();
    await screen.findByText("E1");
    const card = within(cardOf("E1"));
    expect(card.getByText("● En poste")).toBeInTheDocument();
    expect(card.getByText("Professeur | Informatique")).toBeInTheDocument();
    expect(card.getByText("Permanent · Temps plein")).toBeInTheDocument();
    expect(card.getByText("+33 6 12 34 56 78")).toBeInTheDocument();
    expect(card.getByText("15 août 2024")).toBeInTheDocument();
    expect(within(cardOf("E2")).getByText("Durée déterminée · Temps partiel")).toBeInTheDocument();
    expect(within(cardOf("E2")).getByText("● Fin de contrat")).toBeInTheDocument();
  });

  it("sans poste (l'admin) : pas de badge ni de date, des tirets au lieu de « null »", async () => {
    renderPage();
    await screen.findByText("ADM");
    const card = cardOf("ADM");
    expect(within(card).getByText("● Compte institutionnel")).toBeInTheDocument();
    expect(within(card).getByText("Administration")).toBeInTheDocument();
    expect(card).not.toHaveTextContent("null");
    expect(within(card).getAllByText("—")).toHaveLength(3); // courriel, téléphone, date
  });

  it("compteurs : en poste (non suspendus, sans l'admin) et suspendus, sur tous les comptes", async () => {
    renderPage();
    expect(await screen.findByText("2 en poste")).toBeInTheDocument(); // E1 et le compte démo
    expect(screen.getByText("1 suspendu")).toBeInTheDocument();
  });
});

describe("Liste des employés — filtres", () => {
  it("statut : suspendus, hors poste, tous", async () => {
    renderPage();
    await screen.findByText("E1");
    setStatus("suspended");
    expect(names()).toEqual(["Cleo Gamma"]);
    setStatus("offDuty");
    expect(names()).toEqual(["Dan Delta"]);
    setStatus("all");
    expect(names()).toHaveLength(5); // toujours sans le compte démo
  });

  it("décocher « Masquer les comptes démo » les montre, avec une étiquette Démo", async () => {
    renderPage();
    await screen.findByText("E1");
    fireEvent.click(screen.getByLabelText("Masquer les comptes démo"));
    expect(within(cardOf("DEMO-PRO-001")).getByText("Démo")).toBeInTheDocument();
  });

  it("faculté puis département ; les départements se limitent à la faculté", async () => {
    renderPage();
    await screen.findByText("E1");
    setStatus("all");
    fireEvent.change(screen.getByLabelText("Faculté"), { target: { value: "Sciences" } });
    expect(names()).toEqual(["Ana Alpha", "Ben Beta", "Dan Delta"]);
    const depts = Array.from(screen.getByLabelText("Département").options).map((o) => o.textContent);
    expect(depts).toEqual(["Tous les départements", "Informatique (2)", "Physique (1)"]);
    fireEvent.change(screen.getByLabelText("Département"), { target: { value: "Physique" } });
    expect(names()).toEqual(["Dan Delta"]);
    expect(screen.getByText("1 résultat")).toBeInTheDocument();
  });

  it("oublie un département qui n'appartient pas à la nouvelle faculté", async () => {
    renderPage();
    await screen.findByText("E1");
    setStatus("all");
    fireEvent.change(screen.getByLabelText("Département"), { target: { value: "Gestion" } });
    fireEvent.change(screen.getByLabelText("Faculté"), { target: { value: "Sciences" } });
    expect(screen.getByLabelText("Département")).toHaveValue("");
    expect(names()).toEqual(["Ana Alpha", "Ben Beta", "Dan Delta"]);
  });

  it("recherche par code, nom ou poste, et tri", async () => {
    renderPage();
    await screen.findByText("E1");
    setStatus("all");
    fireEvent.change(screen.getByLabelText("Rechercher par code, nom, courriel ou poste"), {
      target: { value: "directrice" },
    });
    expect(names()).toEqual(["Cleo Gamma"]);
    fireEvent.change(screen.getByLabelText("Rechercher par code, nom, courriel ou poste"), { target: { value: "" } });
    fireEvent.change(screen.getByLabelText("Trier par"), { target: { value: "status" } });
    expect(names()).toEqual(["Ana Alpha", "Ben Beta", "Dan Delta", "Cleo Gamma", "Admin Root"]);
    fireEvent.change(screen.getByLabelText("Trier par"), { target: { value: "since" } });
    expect(names()[0]).toBe("Ben Beta"); // arrivé le 6 janvier 2025, le plus récent ; l'admin (sans date) à la fin
    expect(names().at(-1)).toBe("Admin Root");
  });
});

describe("Liste des employés — menu de la carte", () => {
  it("un clic sur la carte ou sur ⋮ ouvre le menu ; Échap le ferme", async () => {
    renderPage();
    await screen.findByText("E1");
    fireEvent.click(cardOf("E1"));
    expect(within(cardOf("E1")).getByRole("menu")).toBeInTheDocument();
    fireEvent.keyDown(document, { key: "Escape" });
    expect(screen.queryByRole("menu")).not.toBeInTheDocument();
    openMenuOf("E2");
    expect(within(cardOf("E2")).getByRole("menu")).toBeInTheDocument();
  });

  it("« Dossier » ouvre la fiche de l'employé", async () => {
    render(
      <MemoryRouter initialEntries={["/employees"]}>
        <Routes>
          <Route path="/employees" element={<EmployeesList user={{ userRole: "Admin" }} />} />
          <Route path="/employee/:code" element={<p>Fiche ouverte</p>} />
        </Routes>
      </MemoryRouter>,
    );
    await screen.findByText("E1");
    openMenuOf("E1");
    fireEvent.click(screen.getByRole("menuitem", { name: "Dossier" }));
    expect(await screen.findByText("Fiche ouverte")).toBeInTheDocument();
  });

  it("« Contrat » ouvre le panneau de l'employé, sans quitter la liste", async () => {
    renderPage();
    await screen.findByText("E1");
    openMenuOf("E1");
    fireEvent.click(screen.getByRole("menuitem", { name: "Contrat" }));
    expect(await screen.findByRole("complementary", { name: "Contrat de Ana Alpha" })).toBeInTheDocument();
    expect(screen.getByRole("article", { name: "Ana Alpha" })).toBeInTheDocument(); // la liste reste là
  });
});

describe("Liste des employés — suspension depuis le menu", () => {
  it("suspendre demande une confirmation, puis met la carte à jour", async () => {
    suspendEmployeeS.mockResolvedValue({ success: true, employee: { ...EMPLOYEES[0], isSuspended: true } });
    renderPage();
    await screen.findByText("E1");
    setStatus("all");
    openMenuOf("E1");
    fireEvent.click(screen.getByLabelText("Suspendre E1"));
    expect(suspendEmployeeS).not.toHaveBeenCalled();
    fireEvent.click(await screen.findByRole("button", { name: "Suspendre" }));
    await waitFor(() => expect(suspendEmployeeS).toHaveBeenCalledWith("E1", true));
    expect(await within(cardOf("E1")).findByText("● Suspendu")).toBeInTheDocument();
  });

  it("réactiver se fait sans confirmation", async () => {
    suspendEmployeeS.mockResolvedValue({ success: true, employee: { ...EMPLOYEES[2], isSuspended: false } });
    renderPage();
    await screen.findByText("E1");
    setStatus("suspended");
    openMenuOf("E3");
    fireEvent.click(screen.getByLabelText("Réactiver E3"));
    await waitFor(() => expect(suspendEmployeeS).toHaveBeenCalledWith("E3", false));
  });

  it("le compte admin ne peut pas être suspendu", async () => {
    renderPage();
    await screen.findByText("ADM");
    openMenuOf("ADM");
    expect(screen.getByLabelText("Suspendre ADM")).toBeDisabled();
  });

  it("affiche le refus du back", async () => {
    suspendEmployeeS.mockResolvedValue({
      success: false,
      status: 403,
      code: "FORBIDDEN_ROLE",
      message: "Un compte admin ne peut pas être suspendu.",
    });
    renderPage();
    await screen.findByText("E1");
    openMenuOf("E1");
    fireEvent.click(screen.getByLabelText("Suspendre E1"));
    fireEvent.click(await screen.findByRole("button", { name: "Suspendre" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("Un compte admin ne peut pas être suspendu.");
  });
});

describe("Liste des employés — téléphone", () => {
  // Écran de téléphone : (max-width: 639px) correspond
  beforeEach(() => {
    window.matchMedia = vi.fn().mockImplementation((query) => ({
      matches: query === "(max-width: 639px)",
      media: query,
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
    }));
  });
  afterEach(() => {
    delete window.matchMedia;
  });

  const rowNames = () =>
    screen.getAllByRole("listitem").map((li) => within(li).getByRole("button").textContent.split("·")[0]);

  it("une ligne par employé (pas de cartes), avec le poste · département", async () => {
    renderPage();
    expect(await screen.findByRole("button", { name: /Ana Alpha/ })).toHaveTextContent("Professeur · Informatique");
    expect(screen.queryByRole("article")).not.toBeInTheDocument();
    expect(screen.getAllByRole("listitem")).toHaveLength(3);
  });

  it("filtres repliés derrière « Filtres », en étiquettes qu'on retire d'un toucher", async () => {
    renderPage();
    await screen.findByRole("button", { name: /Ana Alpha/ });
    expect(screen.queryByLabelText("Statut")).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: /Filtres/ })).toHaveTextContent("2"); // Actifs, Sans démo

    fireEvent.click(screen.getByRole("button", { name: "Retirer le filtre Sans démo" }));
    expect(screen.getAllByRole("listitem")).toHaveLength(4); // + le compte démo

    fireEvent.click(screen.getByRole("button", { name: /Filtres/ }));
    expect(screen.getByLabelText("Statut")).toBeInTheDocument();
  });

  it("toucher une ligne ouvre le volet : appeler, écrire, contrat, dossier, compte", async () => {
    renderPage();
    fireEvent.click(await screen.findByRole("button", { name: /Ana Alpha/ }));
    const sheet = screen.getByRole("dialog", { name: "Ana Alpha" });
    expect(within(sheet).getByRole("link", { name: /Appeler/ })).toHaveAttribute("href", "tel:+33612345678");
    expect(within(sheet).getByRole("link", { name: /Écrire/ })).toHaveAttribute("href", "mailto:ana@myua.ca");
    expect(within(sheet).getByText("Permanent · Temps plein", { exact: false })).toBeInTheDocument();

    fireEvent.click(within(sheet).getByRole("button", { name: "Contrat" }));
    expect(screen.queryByRole("dialog", { name: "Ana Alpha" })).not.toBeInTheDocument();
    expect(await screen.findByRole("complementary", { name: "Contrat de Ana Alpha" })).toBeInTheDocument();
  });

  it("suspendre depuis le volet demande une confirmation", async () => {
    suspendEmployeeS.mockResolvedValue({ success: true, employee: { ...EMPLOYEES[0], isSuspended: true } });
    renderPage();
    fireEvent.click(await screen.findByRole("button", { name: /Ana Alpha/ }));
    fireEvent.click(screen.getByLabelText("Suspendre E1"));
    expect(suspendEmployeeS).not.toHaveBeenCalled();
    fireEvent.click(await screen.findByRole("button", { name: "Suspendre" }));
    await waitFor(() => expect(suspendEmployeeS).toHaveBeenCalledWith("E1", true));
  });

  it("sans téléphone ni courriel (l'admin) : pas de lien « Appeler » ni « Écrire » ; Échap ferme le volet", async () => {
    renderPage();
    fireEvent.click(await screen.findByRole("button", { name: /Admin Root/ }));
    const sheet = screen.getByRole("dialog", { name: "Admin Root" });
    expect(within(sheet).queryByRole("link")).not.toBeInTheDocument();
    expect(within(sheet).getByLabelText("Suspendre ADM")).toBeDisabled();
    fireEvent.keyDown(document, { key: "Escape" });
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(rowNames()).toHaveLength(3);
  });
});
