import { act, render, screen, fireEvent, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import Class from "./class";
import { createCourseS, getCoursesS } from "../../../services/course.service";
import { getProgramsS } from "../../../services/program.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/course.service", () => ({ getCoursesS: vi.fn(), createCourseS: vi.fn() }));
vi.mock("../../../services/program.service", () => ({ getProgramsS: vi.fn() }));

const COURSES = Array.from({ length: 60 }, (_, i) => ({
  programTitle: i < 40 ? "INF-BAC" : "MAT-BAC",
  sigle: `C${i + 1}`,
  fullName: i === 7 ? "Algèbre linéaire" : `Cours ${i + 1}`,
  price: 300 + i,
  credits: (i % 4) + 1,
  winter: true,
  summer: false,
  autumn: true,
}));

const renderPage = (url = "/employee/program/class") =>
  render(
    <MemoryRouter initialEntries={[url]}>
      <Class user={{ code: "ADM" }} />
    </MemoryRouter>,
  );
const firstSigles = () =>
  screen
    .getAllByRole("row")
    .slice(1, 4)
    .map((r) => within(r).getAllByRole("cell")[1].textContent);

beforeEach(() => {
  getCoursesS.mockResolvedValue(COURSES);
  getProgramsS.mockResolvedValue([
    { title: "INF-BAC", programName: "Informatique" },
    { title: "MAT-BAC", programName: "Maths" },
  ]);
});

describe("Cours du programme — liste longue", () => {
  it("25 cours par page, triés par sigle (C2 avant C10)", async () => {
    renderPage();
    expect(await screen.findByText("1 à 25 sur 60 cours")).toBeInTheDocument();
    expect(firstSigles()).toEqual(["C1", "C2", "C3"]);
    fireEvent.click(screen.getByLabelText("Page suivante"));
    expect(screen.getByText("26 à 50 sur 60 cours")).toBeInTheDocument();
  });

  it("recherche par intitulé, sans accents", async () => {
    renderPage();
    await screen.findByText("1 à 25 sur 60 cours");
    fireEvent.change(screen.getByLabelText("Rechercher un cours"), { target: { value: "algebre" } });
    expect(screen.getByText("Algèbre linéaire")).toBeInTheDocument();
    expect(screen.getByText("1 à 1 sur 1 cours")).toBeInTheDocument();
  });

  it("le filtre par programme est gardé, et se combine au tri par en-tête", async () => {
    renderPage();
    await screen.findByText("1 à 25 sur 60 cours");
    fireEvent.change(screen.getByDisplayValue("Tous les programmes"), { target: { value: "MAT-BAC" } });
    expect(screen.getByText("1 à 20 sur 20 cours")).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: /Prix/ }));
    fireEvent.click(screen.getByRole("button", { name: /Prix/ }));
    expect(firstSigles()[0]).toBe("C60");
  });

  it("arrive déjà filtrée sur le programme passé dans l'URL (depuis la page Programmes)", async () => {
    renderPage("/employee/program/class?program=MAT-BAC");
    expect(await screen.findByText("1 à 20 sur 20 cours")).toBeInTheDocument();
    expect(screen.getByDisplayValue("MAT-BAC — Maths")).toBeInTheDocument();
  });
});

describe("Cours du programme — retours du back", () => {
  it("un refus à la création affiche le message du back, et non « Cours créé »", async () => {
    createCourseS.mockResolvedValue({ success: false, status: 409, message: "Le cours INF3405 existe déjà." });
    renderPage();
    fireEvent.click(await screen.findByText("Nouveau cours"));
    const panel = screen.getByText("Créer le cours").closest("form");
    const programSelect = within(panel).getAllByRole("combobox")[0];
    fireEvent.change(programSelect, { target: { value: "INF-BAC" } });
    fireEvent.change(screen.getByPlaceholderText("ex. INF3405"), { target: { value: "INF3405" } });
    fireEvent.click(within(panel).getByLabelText("3"));
    fireEvent.change(screen.getByPlaceholderText("ex. Réseaux informatiques"), { target: { value: "Réseaux" } });
    fireEvent.change(screen.getByPlaceholderText("ex. 450"), { target: { value: "450" } });
    for (const session of ["winter", "summer", "autumn"])
      fireEvent.click(panel.querySelector(`input[name="${session}"][value="1"]`));
    await act(async () => fireEvent.submit(panel));

    expect(createCourseS).toHaveBeenCalled();
    expect(await screen.findByText("Le cours INF3405 existe déjà.")).toBeInTheDocument();
    expect(screen.queryByText(/créé avec succès/)).not.toBeInTheDocument();
  });
});
