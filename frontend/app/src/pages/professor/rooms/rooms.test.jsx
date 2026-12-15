import { fireEvent, render, screen, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import ProfessorRooms from "./rooms";
import { getClassroomsS, getClassesCoursesS } from "../../../services/course.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/course.service", () => ({ getClassroomsS: vi.fn(), getClassesCoursesS: vi.fn() }));

const renderPage = () =>
  render(
    <MemoryRouter>
      <ProfessorRooms user={{ code: "P1", userRole: "Professor" }} />
    </MemoryRouter>,
  );

describe("Salles (professeur) — chargement", () => {
  it("affiche le message du back au lieu d'une liste de salles vide", async () => {
    getClassroomsS.mockResolvedValue({ success: false, status: 403, message: "Accès refusé." });
    getClassesCoursesS.mockResolvedValue([]);
    renderPage();
    expect(await screen.findByRole("alert")).toHaveTextContent("Accès refusé.");
  });

  it("chargement réussi : aucun message", async () => {
    getClassroomsS.mockResolvedValue([{ classeName: "A-101", typeOfClasse: "Classe", capacity: 40 }]);
    getClassesCoursesS.mockResolvedValue([]);
    renderPage();
    expect(await screen.findByText("A-101")).toBeInTheDocument();
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });
});

describe("Salles (professeur) — réservation de démonstration", () => {
  const openBooking = async () => {
    getClassroomsS.mockResolvedValue([{ classeName: "LAB-2", typeOfClasse: "Laboratoire", capacity: 24 }]);
    getClassesCoursesS.mockResolvedValue([]);
    renderPage();
    fireEvent.click(await screen.findByText("Réserver"));
    return screen.getByRole("dialog");
  };

  it("vérifie les champs avant tout envoi", async () => {
    const dialog = await openBooking();
    fireEvent.change(within(dialog).getByLabelText("Début"), { target: { value: "14:00" } });
    fireEvent.change(within(dialog).getByLabelText("Fin"), { target: { value: "13:00" } });
    fireEvent.click(within(dialog).getByText("Envoyer la demande"));

    expect(within(dialog).getByText("Choisissez une date.")).toBeInTheDocument();
    expect(within(dialog).getByText("La fin doit être après le début.")).toBeInTheDocument();
    expect(screen.getByRole("dialog")).toBeInTheDocument();
  });

  it("demande valide : rien n'est envoyé, un avertissement le dit", async () => {
    const dialog = await openBooking();
    fireEvent.change(within(dialog).getByLabelText("Date"), { target: { value: "2099-01-15" } });
    fireEvent.change(within(dialog).getByLabelText("Début"), { target: { value: "09:00" } });
    fireEvent.change(within(dialog).getByLabelText("Fin"), { target: { value: "12:00" } });
    fireEvent.change(within(dialog).getByLabelText("Motif"), { target: { value: "Examen" } });
    fireEvent.click(within(dialog).getByText("Envoyer la demande"));

    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(screen.getByRole("status")).toHaveTextContent("La réservation de salle n'est pas comprise dans la démo.");
  });
});
