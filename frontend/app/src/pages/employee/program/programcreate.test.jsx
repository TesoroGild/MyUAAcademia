import { act, render, screen, fireEvent, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import ProgramCreate from "./programcreate";
import { createProgramS, getProgramsS } from "../../../services/program.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/program.service", () => ({ getProgramsS: vi.fn(), createProgramS: vi.fn() }));

const PROGRAMS = [
  { title: "INF-BAC", programName: "Informatique", grade: "Bachelor", department: "Informatique", faculty: "Sciences" },
  {
    title: "MAT-BAC",
    programName: "Mathématiques",
    grade: "Bachelor",
    department: "Mathématiques",
    faculty: "Sciences",
  },
  { title: "GES-MAS", programName: "Gestion", grade: "Master", department: "Gestion", faculty: "Gestion" },
  {
    title: "IA-MIC",
    programName: "Intelligence artificielle",
    grade: "Micro",
    department: "Informatique",
    faculty: "Sciences",
  },
];

const renderPage = () =>
  render(
    <MemoryRouter>
      <ProgramCreate user={{ code: "ADM" }} />
    </MemoryRouter>,
  );
const tile = (name) => screen.getByRole("button", { name: new RegExp(`^${name} :`) });

beforeEach(() => getProgramsS.mockResolvedValue(PROGRAMS));

describe("Programmes — tuiles des niveaux", () => {
  it("une tuile par niveau, dans l'ordre des études, avec son nombre de programmes", async () => {
    renderPage();
    expect(await screen.findByRole("button", { name: "Baccalauréat : 2 programme(s)" })).toBeInTheDocument();
    const labels = screen
      .getAllByRole("button", { name: / : \d+ programme/ })
      .map((b) => b.getAttribute("aria-label").split(" :")[0]);
    expect(labels.slice(0, 5)).toEqual(["Certificat", "BTS", "Baccalauréat", "Master", "Doctorat"]);
  });

  it("un niveau inconnu du front a quand même sa tuile (clé brute)", async () => {
    renderPage();
    expect(await screen.findByRole("button", { name: "Micro : 1 programme(s)" })).toBeInTheDocument();
  });

  it("un clic ouvre le niveau ; le fil d'Ariane ramène aux tuiles", async () => {
    renderPage();
    await screen.findByText("Programmes");
    fireEvent.click(await screen.findByRole("button", { name: /^Baccalauréat :/ }));
    expect(screen.getByText("INF-BAC")).toBeInTheDocument();
    expect(screen.queryByText("GES-MAS")).not.toBeInTheDocument();
    const crumb = screen.getByRole("navigation", { name: "Fil d'Ariane" });
    fireEvent.click(within(crumb).getByText("Niveaux"));
    expect(tile("Master")).toBeInTheDocument();
  });

  it("la recherche sur les tuiles cherche dans tous les niveaux", async () => {
    renderPage();
    await screen.findByRole("button", { name: /^Master :/ });
    fireEvent.change(screen.getByLabelText("Rechercher un programme"), { target: { value: "gestion" } });
    expect(screen.getByText("GES-MAS")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /^Master :/ })).not.toBeInTheDocument();
  });
});

describe("Programmes — dans un niveau", () => {
  it("filtre par département et trie par nom", async () => {
    renderPage();
    fireEvent.click(await screen.findByRole("button", { name: /^Baccalauréat :/ }));
    const titles = () => screen.getAllByText(/-BAC$/).map((n) => n.textContent);
    expect(titles()).toEqual(["INF-BAC", "MAT-BAC"]);
    fireEvent.change(screen.getByLabelText("Trier par"), { target: { value: "title|desc" } });
    expect(titles()).toEqual(["MAT-BAC", "INF-BAC"]);
    fireEvent.change(screen.getByLabelText("Département"), { target: { value: "Informatique" } });
    expect(titles()).toEqual(["INF-BAC"]);
  });

  it("un clic sur un programme mène à ses cours (page déjà filtrée)", async () => {
    renderPage();
    fireEvent.click(await screen.findByRole("button", { name: /^Baccalauréat :/ }));
    expect(screen.getByRole("link", { name: "Voir les cours de INF-BAC" })).toHaveAttribute(
      "href",
      "/employee/program/class?program=INF-BAC",
    );
  });

  it("un niveau vide l'annonce", async () => {
    renderPage();
    fireEvent.click(await screen.findByRole("button", { name: /^Doctorat :/ }));
    expect(screen.getByText("Aucun programme en Doctorat.")).toBeInTheDocument();
  });

  it("ne plante pas si les programmes ne se chargent pas", async () => {
    getProgramsS.mockResolvedValue({ success: false, message: "Impossible de contacter le serveur" });
    renderPage();
    expect(await screen.findByRole("button", { name: "Master : 0 programme(s)" })).toBeInTheDocument();
  });
});

describe("Programmes — retours du back", () => {
  it("un refus à la création affiche le message du back, et non « créé avec succès »", async () => {
    createProgramS.mockResolvedValue({ success: false, status: 409, message: "Le programme INF-BACC existe déjà." });
    renderPage();
    fireEvent.click(await screen.findByText("Nouveau programme"));
    const form = screen.getByText("Créer le programme").closest("form");
    fireEvent.change(screen.getByPlaceholderText("ex. INF-BACC"), { target: { value: "INF-BACC" } });
    fireEvent.change(screen.getByPlaceholderText("ex. Baccalauréat en informatique"), { target: { value: "Bacc" } });
    fireEvent.change(screen.getByPlaceholderText("Décrivez le programme..."), { target: { value: "Un programme." } });
    // Niveau, département, faculté : la première vraie option de chaque liste
    for (const select of within(form).getAllByRole("combobox"))
      fireEvent.change(select, { target: { value: [...select.options].find((o) => o.value).value } });
    await act(async () => fireEvent.submit(form));

    expect(createProgramS).toHaveBeenCalled();
    expect(await screen.findByText("Le programme INF-BACC existe déjà.")).toBeInTheDocument();
    expect(screen.queryByText(/créé avec succès/)).not.toBeInTheDocument();
  });
});
