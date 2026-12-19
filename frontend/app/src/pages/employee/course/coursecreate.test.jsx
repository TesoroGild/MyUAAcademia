import { act, fireEvent, render, screen, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import CourseCreate from "./coursecreate";
import {
  createClasseCourseS,
  getClassesCoursesS,
  getCoursesS,
  getProgramCoursesS,
} from "../../../services/course.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/program.service", () => ({
  getProgramsS: vi.fn().mockResolvedValue([{ title: "INF", programName: "Informatique" }]),
}));
vi.mock("../../../services/course.service", () => ({
  getClassroomsS: vi.fn().mockResolvedValue([{ classeName: "A-101" }]),
  getClassesCoursesS: vi.fn(),
  getProgramCoursesS: vi.fn(),
  getCoursesS: vi.fn(),
  createClasseCourseS: vi.fn(),
  copySessionS: vi.fn(),
}));

// Les champs du formulaire de création (la copie de session, sur la même page, a aussi un champ « Session »)
const form = () => screen.getByText("Salle de classe").closest("form");
const fieldOf = (label) => within(within(form()).getByText(label).parentElement).getByRole("combobox");
const choose = (label, value) => fireEvent.change(fieldOf(label), { target: { value } });

const renderPage = async () => {
  render(
    <MemoryRouter>
      <CourseCreate user={{ code: "emp1", userRole: "Admin" }} />
    </MemoryRouter>,
  );
  await act(async () => {});
};

const fillAndSubmit = async () => {
  choose("Année académique", fieldOf("Année académique").options[1].value);
  choose("Session", "Hiver");
  choose("Cours", "INF1070");
  choose("Salle de classe", "A-101");
  choose("Jour", "Lundi");
  choose("Heure de début", "09:00");
  choose("Heure de fin", "12:00"); // 3 h : la durée maximale permise
  await act(async () => fireEvent.submit(form()));
};

beforeEach(() => {
  vi.clearAllMocks();
  getClassesCoursesS.mockResolvedValue([]);
  // Catalogue : deux cours d'informatique et un de maths ; le programme INF n'a que les deux premiers
  getCoursesS.mockResolvedValue([
    { sigle: "INF1070", fullName: "Intro", winter: 1, summer: 0, autumn: 1 },
    { sigle: "INF2000", fullName: "Avancé", winter: 0, summer: 0, autumn: 1 },
    { sigle: "MAT1000", fullName: "Calcul", winter: 1, summer: 1, autumn: 1 },
  ]);
  getProgramCoursesS.mockResolvedValue([
    { sigle: "INF1070", fullName: "Intro", winter: 1, summer: 0, autumn: 1 },
    { sigle: "INF2000", fullName: "Avancé", winter: 0, summer: 0, autumn: 1 },
  ]);
});

const courseOptions = () =>
  Array.from(fieldOf("Cours").options)
    .map((o) => o.value)
    .filter(Boolean);

describe("Cours proposés", () => {
  it("la session suffit : les cours offerts apparaissent sans choisir de programme", async () => {
    await renderPage();
    expect(fieldOf("Cours")).toBeDisabled(); // sans session

    choose("Session", "Hiver");
    expect(fieldOf("Cours")).toBeEnabled();
    expect(courseOptions()).toEqual(["INF1070", "MAT1000"]);

    choose("Session", "Automne");
    expect(courseOptions()).toEqual(["INF1070", "INF2000", "MAT1000"]);
    expect(getCoursesS).toHaveBeenCalledTimes(1); // le catalogue n'est chargé qu'une fois
  });

  it("le programme est un filtre facultatif, demandé au format attendu par l'API", async () => {
    await renderPage();
    choose("Session", "Automne");
    await act(async () => choose("Programme", "INF"));

    // Régression : le titre partait seul, en formulaire, et l'API répondait 415
    expect(getProgramCoursesS).toHaveBeenCalledWith({ programsTitles: ["INF"] });
    expect(courseOptions()).toEqual(["INF1070", "INF2000"]);

    choose("Session", "Hiver");
    expect(courseOptions()).toEqual(["INF1070"]);

    await act(async () => choose("Programme", ""));
    expect(courseOptions()).toEqual(["INF1070", "MAT1000"]);
  });

  it("un cours non offert à la nouvelle session est désélectionné", async () => {
    await renderPage();
    choose("Session", "Automne");
    choose("Cours", "INF2000");

    await act(async () => choose("Session", "Hiver"));

    expect(fieldOf("Cours").value).toBe("");
  });

  it("catalogue impossible à charger : le message du back", async () => {
    getCoursesS.mockResolvedValue({ success: false, status: 500, message: "Une erreur inattendue est survenue." });
    await renderPage();
    expect(screen.getByText("Une erreur inattendue est survenue.")).toBeInTheDocument();
  });
});

describe("Créer une séance", () => {
  it("un refus du back affiche son message, et non « Séance créée »", async () => {
    createClasseCourseS.mockResolvedValue({ success: false, status: 400, message: "Salle inconnue." });
    await renderPage();
    await fillAndSubmit();

    expect(createClasseCourseS).toHaveBeenCalled();
    expect(await screen.findByText("Salle inconnue.")).toBeInTheDocument();
    expect(screen.queryByText(/Séance créée/)).not.toBeInTheDocument();
  });

  it("un succès annonce la séance créée", async () => {
    createClasseCourseS.mockResolvedValue({ success: true, classeCourse: { id: 1 } });
    await renderPage();
    await fillAndSubmit();
    expect(await screen.findByText(/Séance créée — INF1070/)).toBeInTheDocument();
  });

  it("séances existantes impossibles à charger : prévient au lieu de garder un objet comme liste", async () => {
    getClassesCoursesS.mockResolvedValue({
      success: false,
      status: 500,
      message: "Une erreur inattendue est survenue.",
    });
    await renderPage();
    expect(await screen.findByText("Une erreur inattendue est survenue.")).toBeInTheDocument();
  });
});
