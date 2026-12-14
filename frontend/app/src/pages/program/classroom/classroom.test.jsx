import { act, render, screen, fireEvent, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import Classroom from "./classroom";
import { createClassroomS, getClassroomsS } from "../../../services/course.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/course.service", () => ({ getClassroomsS: vi.fn(), createClassroomS: vi.fn() }));

const ROOMS = Array.from({ length: 30 }, (_, i) => ({
  classeName: `A-${i + 1}`,
  typeOfClasse: i % 3 ? "Classe" : "Laboratoire",
  capacity: 20 + i,
}));

const renderPage = () =>
  render(
    <MemoryRouter>
      <Classroom user={{ code: "ADM" }} />
    </MemoryRouter>,
  );
const firstCodes = () =>
  screen
    .getAllByRole("row")
    .slice(1, 3)
    .map((r) => within(r).getAllByRole("cell")[0].textContent);

beforeEach(() => getClassroomsS.mockResolvedValue(ROOMS));

describe("Salles — liste longue", () => {
  it("pagine, recherche par code et trie par capacité", async () => {
    renderPage();
    expect(await screen.findByText("1 à 25 sur 30 salle(s)")).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: /Capacité/ }));
    fireEvent.click(screen.getByRole("button", { name: /Capacité/ }));
    expect(firstCodes()).toEqual(["A-30", "A-29"]);
    fireEvent.change(screen.getByLabelText("Rechercher une salle"), { target: { value: "A-1" } });
    expect(screen.getByText(/sur 11 salle\(s\)/)).toBeInTheDocument();
  });

  it("le filtre par type est gardé", async () => {
    renderPage();
    fireEvent.click(await screen.findByRole("button", { name: /^Laboratoire/ }));
    expect(screen.getByText("1 à 10 sur 10 salle(s)")).toBeInTheDocument();
  });

  it("chaque salle mène à son planning", async () => {
    renderPage();
    await screen.findByText("1 à 25 sur 30 salle(s)");
    expect(screen.getByRole("link", { name: "Planning de la salle A-1" })).toHaveAttribute(
      "href",
      "/adminplanning?room=A-1",
    );
  });
});

describe("Salles — retours du back", () => {
  it("un refus à l'ajout affiche le message du back, et non « Salle ajoutée »", async () => {
    createClassroomS.mockResolvedValue({ success: false, status: 409, message: "La salle A-1420 existe déjà." });
    renderPage();
    fireEvent.click(await screen.findByText("Nouvelle salle"));
    fireEvent.change(screen.getByPlaceholderText("ex. A-1420"), { target: { value: "A-1420" } });
    fireEvent.change(screen.getByText("Type de salle").parentElement.querySelector("select"), {
      target: { value: "Amphithéâtre" },
    });
    fireEvent.change(screen.getByPlaceholderText("ex. 45"), { target: { value: "45" } });
    await act(async () => fireEvent.click(screen.getByText("Ajouter la salle")));

    expect(await screen.findByText("La salle A-1420 existe déjà.")).toBeInTheDocument();
    expect(screen.queryByText(/ajoutée/)).not.toBeInTheDocument();
  });

  it("des salles impossibles à charger : le message du back au lieu d'une liste vide", async () => {
    getClassroomsS.mockResolvedValue({ success: false, status: 500, message: "Une erreur inattendue est survenue." });
    renderPage();
    expect(await screen.findByText("Une erreur inattendue est survenue.")).toBeInTheDocument();
  });
});
