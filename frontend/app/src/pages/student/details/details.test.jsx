import { render, screen, fireEvent, waitFor, within } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { vi } from "vitest";
import StudentDetails from "./details";
import { getStudentS } from "../../../services/user.service";
import { update } from "../../../services/profile.service";
import { getStudentProgramsS } from "../../../services/program.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/user.service", () => ({ getStudentS: vi.fn() }));
vi.mock("../../../services/files.service", () => ({
  getFilesS: vi.fn().mockResolvedValue({ success: true, files: [] }),
}));
vi.mock("../../../services/program.service", () => ({
  getStudentProgramsS: vi.fn().mockResolvedValue({ success: true, programs: [] }),
  reviewApplicationsS: vi.fn(),
}));
vi.mock("../../../services/profile.service", () => ({ update: vi.fn() }));

const STUDENT = {
  permanentCode: "CHEW7758200122",
  firstName: "Wei",
  lastName: "Chen",
  birthDay: "2001-04-17",
  sexe: "M",
  nationality: "Canadienne",
  legalStatus: "StudyPermit",
  phoneNumber: "+15145550123",
  nas: 123456789,
  streetAddress: "1 rue X",
  personalEmail: "wei@example.com",
  professionalEmail: "wei.chen@myua.ca",
};

const renderAs = (viewer) =>
  render(
    <MemoryRouter
      initialEntries={[viewer.userRole === "Student" ? "/student" : `/admin/student/${STUDENT.permanentCode}`]}
    >
      <Routes>
        <Route path="/student" element={<StudentDetails user={viewer} />} />
        <Route path="/admin/student/:permanentcode" element={<StudentDetails user={viewer} />} />
      </Routes>
    </MemoryRouter>,
  );

const openModal = async () => {
  fireEvent.click(await screen.findByText("Modifier le profil"));
  await screen.findByText("Enregistrer les modifications");
};

beforeEach(() => {
  vi.clearAllMocks();
  getStudentS.mockResolvedValue(STUDENT);
});

describe("Profil étudiant — qui modifie quoi", () => {
  it("l'étudiant voit ses coordonnées et son mot de passe, pas l'identité", async () => {
    renderAs({ userRole: "Student", permanentCode: STUDENT.permanentCode });
    await openModal();
    expect(screen.getByText("Coordonnées")).toBeInTheDocument();
    expect(screen.getByLabelText("Nouveau mot de passe")).toBeInTheDocument();
    expect(screen.queryByText("Identité")).not.toBeInTheDocument();
    expect(screen.queryByLabelText(/^Nom/)).not.toBeInTheDocument();
  });

  it("la direction voit l'identité, pas le mot de passe", async () => {
    renderAs({ userRole: "Director", code: "DIR001" });
    await openModal();
    expect(screen.getByText("Identité")).toBeInTheDocument();
    expect(screen.getByLabelText(/^Nom/)).toHaveValue("Chen");
    expect(screen.queryByLabelText("Nouveau mot de passe")).not.toBeInTheDocument();
  });

  it("affiche le statut légal et le sexe en français", async () => {
    renderAs({ userRole: "Admin", code: "ADM001" });
    expect(await screen.findByText("Permis d'études")).toBeInTheDocument();
    expect(screen.getByText("Masculin")).toBeInTheDocument();
  });
});

describe("Profil étudiant — enregistrement", () => {
  it("l'étudiant n'envoie aucun champ d'identité, ni un mot de passe vide", async () => {
    update.mockResolvedValue({ success: true, student: STUDENT });
    renderAs({ userRole: "Student", permanentCode: STUDENT.permanentCode });
    await openModal();
    fireEvent.click(screen.getByText("Enregistrer les modifications"));
    await waitFor(() =>
      expect(update).toHaveBeenCalledWith({
        permanentCode: STUDENT.permanentCode,
        phoneNumber: "+15145550123",
        personalEmail: "wei@example.com",
        streetAddress: "1 rue X",
        nas: 123456789,
      }),
    );
  });

  it("la direction corrige le nom : le nouveau courriel scolaire renvoyé s'affiche", async () => {
    update.mockResolvedValue({
      success: true,
      student: { ...STUDENT, lastName: "Chan", professionalEmail: "wei.chan@myua.ca" },
    });
    renderAs({ userRole: "Director", code: "DIR001" });
    await openModal();
    fireEvent.change(screen.getByLabelText(/^Nom/), { target: { value: "Chan" } });
    fireEvent.click(screen.getByText("Enregistrer les modifications"));
    await waitFor(() =>
      expect(update).toHaveBeenCalledWith(
        expect.objectContaining({
          lastName: "Chan",
          birthDay: "2001-04-17",
          sexe: "M",
          legalStatus: "StudyPermit",
        }),
      ),
    );
    expect(await screen.findByText("wei.chan@myua.ca")).toBeInTheDocument();
  });

  it("affiche le refus du back dans la fenêtre, sans la fermer", async () => {
    update.mockResolvedValue({
      success: false,
      status: 403,
      code: "FORBIDDEN_ROLE",
      message: "Ces informations ne peuvent être modifiées que par le registrariat.",
    });
    renderAs({ userRole: "Director", code: "DIR001" });
    await openModal();
    fireEvent.click(screen.getByText("Enregistrer les modifications"));
    expect(await screen.findByRole("alert")).toHaveTextContent("registrariat");
    expect(screen.getByText("Enregistrer les modifications")).toBeInTheDocument();
  });
});

describe("Profil étudiant — dossier introuvable", () => {
  it("affiche le message du back au lieu d'une fiche vide", async () => {
    getStudentS.mockResolvedValue({ success: false, status: 404, message: "Étudiant introuvable." });
    renderAs({ userRole: "Admin", code: "emp1" });
    expect(await screen.findByRole("alert")).toHaveTextContent("Étudiant introuvable.");
    expect(screen.queryByText("Modifier le profil")).not.toBeInTheDocument();
  });

  it("serveur injoignable : un message quand même", async () => {
    getStudentS.mockResolvedValue({ success: false, message: "Impossible de contacter le serveur" });
    renderAs({ userRole: "Admin", code: "emp1" });
    expect(await screen.findByRole("alert")).toHaveTextContent("Impossible de contacter le serveur");
  });
});

describe("Carte étudiante — programmes", () => {
  const INF = {
    title: "BAC-INF",
    programName: "Baccalauréat en informatique",
    grade: "Bachelor",
    faculty: "Sciences",
    department: "Informatique",
    status: "Enrolled",
    hasFinished: false,
  };
  const MATH = {
    title: "CERT-MAT",
    programName: "Certificat en mathématiques",
    grade: "Certificate",
    faculty: "Sciences",
    department: "Mathématiques",
    status: "Pending",
    hasFinished: false,
  };
  const DRT = {
    title: "BAC-DRT",
    programName: "Baccalauréat en droit",
    grade: "Bachelor",
    faculty: "Droit",
    department: "Droit civil",
    status: "Enrolled",
    hasFinished: true,
  };

  it("affiche une ligne par programme en cours, sans les candidatures ni les diplômes", async () => {
    getStudentProgramsS.mockResolvedValueOnce({ success: true, programs: [INF, MATH, DRT] });
    renderAs({ userRole: "Admin", code: "ADM001" });
    const card = (await screen.findByText("Programme(s) en cours")).parentElement;
    expect(await within(card).findByText("BAC-INF · Baccalauréat en informatique")).toBeInTheDocument();
    expect(within(card).getByText("Informatique")).toBeInTheDocument();
    expect(within(card).queryByText(/CERT-MAT/)).not.toBeInTheDocument();
    expect(within(card).queryByText(/BAC-DRT/)).not.toBeInTheDocument();
  });

  it("indique l'absence de programme en cours", async () => {
    renderAs({ userRole: "Admin", code: "ADM001" });
    expect(await screen.findByText("Aucun programme en cours")).toBeInTheDocument();
  });

  it("programmes impossibles à charger : le message du back, et non « Aucun programme en cours »", async () => {
    getStudentProgramsS.mockResolvedValueOnce({
      success: false,
      status: 500,
      message: "Une erreur inattendue est survenue.",
    });
    renderAs({ userRole: "Admin", code: "ADM001" });
    expect(await screen.findByRole("alert")).toHaveTextContent("Une erreur inattendue est survenue.");
    expect(screen.queryByText("Aucun programme en cours")).not.toBeInTheDocument();
  });

  it("montre le département dans les candidatures", async () => {
    getStudentProgramsS.mockResolvedValueOnce({ success: true, programs: [MATH] });
    renderAs({ userRole: "Admin", code: "ADM001" });
    expect(await screen.findByText("Mathématiques")).toBeInTheDocument();
  });
});
