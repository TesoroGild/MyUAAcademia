import { act, fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import AddStudentsNotes from "./addnotes";
import { addNotesS } from "../../../services/bulletin.service";
import { getProfCourseS } from "../../../services/course.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/course.service", () => ({
  getProfCourseS: vi.fn().mockResolvedValue({ success: true, courses: [] }),
}));
vi.mock("../../../services/bulletin.service", () => ({ addNotesS: vi.fn() }));
vi.mock("../../../services/user.service", () => ({
  getStudentsInProgramS: vi.fn().mockResolvedValue({
    success: true,
    students: [
      { permanentCode: "CHEW7758200122", firstName: "Wei", lastName: "Chen", grade: "", mention: "" },
      { permanentCode: "GONE7", firstName: "Ana", lastName: "Gone", grade: "", mention: "" },
    ],
  }),
}));

// Arrivée directe sur la saisie d'un cours (comme depuis « Cours dispensés »)
const renderPage = async () => {
  render(
    <MemoryRouter
      initialEntries={[{ pathname: "/professor/grades", state: { classeCourse: { id: 21, courseSigle: "INF1070" } } }]}
    >
      <AddStudentsNotes user={{ code: "PROF1", userRole: "Professor" }} />
    </MemoryRouter>,
  );
  await screen.findByText("GONE7");
};

beforeEach(() => addNotesS.mockReset());

const save = () => act(async () => fireEvent.click(screen.getByText("Enregistrer les notes")));

describe("Saisie des notes — lot refusé", () => {
  it("surligne les lignes nommées par le back et affiche son message", async () => {
    addNotesS.mockResolvedValue({
      success: false,
      status: 404,
      message: "Étudiants introuvables : GONE7. Aucune note n'a été enregistrée.",
      errors: { permanentCodes: ["GONE7"] },
    });
    await renderPage();
    await save();

    expect(await screen.findByText(/Étudiants introuvables : GONE7/)).toBeInTheDocument();
    expect(screen.getByText("GONE7").closest("tr")).toHaveClass("bg-red-50");
    expect(screen.getByText("CHEW7758200122").closest("tr")).not.toHaveClass("bg-red-50");
  });
});

describe("Saisie des notes — cours du prof", () => {
  it("cours impossibles à charger : le message du back au lieu d'une liste vide", async () => {
    getProfCourseS.mockResolvedValueOnce({
      success: false,
      status: 500,
      message: "Une erreur inattendue est survenue.",
    });
    render(
      <MemoryRouter>
        <AddStudentsNotes user={{ code: "PROF1", userRole: "Professor" }} />
      </MemoryRouter>,
    );
    expect(await screen.findByText("Une erreur inattendue est survenue.")).toBeInTheDocument();
  });
});

describe("Saisie des notes — fichier CSV", () => {
  const gradeInputOf = (code) => screen.getByText(code).closest("tr").querySelector("input");

  it("l'import reporte les notes à l'écran sans rien enregistrer, et signale les codes inconnus", async () => {
    await renderPage();
    const file = new File(["\uFEFFcode_permanent;note\r\nCHEW7758200122;85,5\r\nZZZZ99999999;70\r\n"], "notes.csv", {
      type: "text/csv",
    });
    fireEvent.change(document.querySelector('input[type="file"]'), { target: { files: [file] } });

    expect(await screen.findByText(/1 note reportée à l'écran/)).toHaveTextContent(
      "Codes inconnus dans ce cours, ignorés : ZZZZ99999999.",
    );
    expect(gradeInputOf("CHEW7758200122")).toHaveValue("85.5");
    expect(gradeInputOf("GONE7")).toHaveValue("");
    expect(addNotesS).not.toHaveBeenCalled();
  });

  it("le modèle se télécharge sous le nom notes_SIGLE_….csv", async () => {
    URL.createObjectURL = vi.fn(() => "blob:modele");
    URL.revokeObjectURL = vi.fn();
    const click = vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(() => {});
    await renderPage();
    fireEvent.click(screen.getByText("Télécharger le modèle"));

    expect(click).toHaveBeenCalledTimes(1);
    expect(click.mock.instances[0].download).toBe("notes_INF1070.csv");
    click.mockRestore();
  });
});

describe("Saisie des notes — mentions du back", () => {
  it("propose les 13 mentions du back et envoie leur nom (« APlus »), pas « A+ »", async () => {
    addNotesS.mockResolvedValue({ success: true });
    await renderPage();
    const select = screen.getByText("CHEW7758200122").closest("tr").querySelector("select");
    const options = Array.from(select.options).filter((o) => o.value);
    expect(options.map((o) => o.textContent)).toEqual([
      "A+",
      "A",
      "A-",
      "B+",
      "B",
      "B-",
      "C+",
      "C",
      "C-",
      "D+",
      "D",
      "D-",
      "E",
    ]);

    for (const tr of screen.getAllByRole("row").slice(1)) {
      fireEvent.change(tr.querySelector("select"), { target: { value: "APlus" } });
    }
    await save();

    const sent = addNotesS.mock.calls[0][0];
    expect(JSON.stringify(sent)).toContain('"mention":"APlus"');
    expect(JSON.stringify(sent)).not.toContain('"A+"');
  });
});
