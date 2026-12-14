import { render, screen, fireEvent } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import AdminPlanning from "./adminplanning";
import { getClassesCoursesS, getClassroomsS } from "../../services/course.service";
import { getEmployeesS } from "../../services/employee.service";

vi.mock("../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../services/course.service", () => ({ getClassesCoursesS: vi.fn(), getClassroomsS: vi.fn() }));
vi.mock("../../services/employee.service", () => ({ getEmployeesS: vi.fn() }));

// Même salle, même jour, même heure : seule la session (nom ET année) les distingue
const COURSES = [
  {
    id: 1,
    courseSigle: "INF-AUT26",
    classeName: "A-101",
    jours: "Jeudi",
    startTime: "09:00",
    endTime: "12:00",
    sessionCourse: "Automne",
    yearCourse: "2026",
    taughtBy: "P1",
  },
  {
    id: 2,
    courseSigle: "INF-HIV26",
    classeName: "A-101",
    jours: "Jeudi",
    startTime: "09:00",
    endTime: "12:00",
    sessionCourse: "Hiver",
    yearCourse: "2026",
    taughtBy: "P1",
  },
  {
    id: 3,
    courseSigle: "INF-HIV27",
    classeName: "A-101",
    jours: "Lundi",
    startTime: "13:00",
    endTime: "16:00",
    sessionCourse: "Hiver",
    yearCourse: "2027",
    taughtBy: null,
  },
];

// Seule Date est simulée : jeudi 3 décembre 2026, en pleine session d'Automne 2026
beforeAll(() => {
  vi.useFakeTimers({ toFake: ["Date"] });
  vi.setSystemTime(new Date(2026, 11, 3, 10));
});
afterAll(() => vi.useRealTimers());
beforeEach(() => {
  getClassesCoursesS.mockResolvedValue(COURSES);
  getClassroomsS.mockResolvedValue([{ classeName: "A-101", typeOfClasse: "Classe", capacity: 40 }]);
  getEmployeesS.mockResolvedValue([{ code: "P1", firstName: "Marie", lastName: "Dupont", userRole: "Professor" }]);
});

const renderAt = (url) =>
  render(
    <MemoryRouter initialEntries={[url]}>
      <AdminPlanning user={{ userRole: "Admin" }} />
    </MemoryRouter>,
  );

describe("Planning du personnel — salle et session", () => {
  it("?room= ouvre directement le planning de la salle, pour la session en cours", async () => {
    renderAt("/adminplanning?room=A-101");
    expect(await screen.findAllByText("INF-AUT26")).not.toHaveLength(0);
    expect(screen.getByText(/1 cours planifié · Automne 2026/)).toBeInTheDocument();
    // Hiver 2026, même créneau : pas mélangé
    expect(screen.queryByText("INF-HIV26")).not.toBeInTheDocument();
  });

  it("en mode salle, le professeur s'affiche sous le cours", async () => {
    renderAt("/adminplanning?room=A-101");
    expect(await screen.findByText("Marie Dupont")).toBeInTheDocument();
  });

  it("les sessions proposées : précédente, en cours, suivante (avec l'année)", async () => {
    renderAt("/adminplanning?room=A-101");
    await screen.findAllByText("INF-AUT26");
    const group = screen.getByRole("group", { name: "Session" });
    expect(group).toHaveTextContent("Été 2026");
    expect(group).toHaveTextContent("Automne 2026");
    expect(group).toHaveTextContent("Hiver 2027");
  });

  it("changer de session montre ses cours, depuis sa première semaine ; « Sans professeur » si personne", async () => {
    renderAt("/adminplanning?room=A-101");
    await screen.findAllByText("INF-AUT26");
    fireEvent.click(screen.getByRole("button", { name: "Hiver 2027" }));
    expect(screen.getAllByText("INF-HIV27")).not.toHaveLength(0);
    expect(screen.queryByText("INF-AUT26")).not.toBeInTheDocument();
    expect(screen.getByText("Sans professeur")).toBeInTheDocument();
    // Première semaine de la session : impossible de reculer
    expect(screen.getByLabelText("Semaine précédente")).toBeDisabled();
  });
});

describe("Planning du personnel — chargement refusé", () => {
  it("affiche le message du back au lieu d'un planning vide sans explication", async () => {
    getClassroomsS.mockResolvedValue({ success: false, status: 500, message: "Une erreur inattendue est survenue." });
    renderAt("/adminplanning");
    expect(await screen.findByRole("alert")).toHaveTextContent("Une erreur inattendue est survenue.");
  });
});
