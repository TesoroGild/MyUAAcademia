import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import ProgramChoice from "./choice";
import { getMyApplicationsS, respondToApplicationsS } from "../../../services/program.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => <div data-testid="sidebar" /> }));
vi.mock("../../../services/program.service", () => ({
  getMyApplicationsS: vi.fn(),
  respondToApplicationsS: vi.fn(),
}));
vi.mock("../../../services/auth.service", () => ({ logoutS: vi.fn() }));

const mockNavigate = vi.fn();
vi.mock("react-router-dom", async () => {
  const actual = await vi.importActual("react-router-dom");
  return { ...actual, useNavigate: () => mockNavigate };
});

const app = (title, status, extra = {}) => ({
  title,
  status,
  programName: `Prog ${title}`,
  grade: "Bachelor",
  faculty: "Sciences",
  ...extra,
});

const renderPage = ({ apps = [], phase = "none", refreshUser = vi.fn().mockResolvedValue(true) } = {}) => {
  getMyApplicationsS.mockResolvedValue({ success: true, programs: apps });
  render(
    <MemoryRouter>
      <ProgramChoice user={{ firstName: "Test", lastName: "User", phase }} refreshUser={refreshUser} />
    </MemoryRouter>,
  );
  return { refreshUser };
};

beforeEach(() => vi.clearAllMocks());

describe("Mes candidatures — bandeaux et bouton Postuler", () => {
  it("invite à choisir ses programmes quand il n'y a aucune candidature", async () => {
    renderPage();
    expect(await screen.findByText("Choisissez vos programmes")).toBeInTheDocument();
    expect(screen.getByText("Choisir mes programmes")).toBeInTheDocument();
  });

  it("affiche « en cours d'étude » quand une candidature est en attente", async () => {
    renderPage({ apps: [app("A", "Pending")], phase: "waiting" });
    expect(await screen.findByText("Votre dossier est en cours d'étude")).toBeInTheDocument();
  });

  it("affiche le motif d'un refus", async () => {
    renderPage({ apps: [app("A", "Refused", { refusalReason: "Dossier incomplet" })], phase: "refused" });
    expect(await screen.findByText("Motif : Dossier incomplet")).toBeInTheDocument();
  });

  it("masque Postuler quand 3 candidatures sont en cours", async () => {
    renderPage({ apps: [app("A", "Pending"), app("B", "Accepted"), app("C", "Enrolled")], phase: "active" });
    expect(await screen.findByText("3 candidatures en cours maximum")).toBeInTheDocument();
    expect(screen.queryByText("Postuler à un programme")).not.toBeInTheDocument();
  });

  it("ne compte pas les candidatures refusées ou déclinées dans la limite", async () => {
    renderPage({ apps: [app("A", "Refused"), app("B", "Declined"), app("C", "Pending")], phase: "waiting" });
    expect(await screen.findByText("Postuler à un programme")).toBeInTheDocument();
  });

  it("affiche l'erreur du service si le chargement échoue", async () => {
    getMyApplicationsS.mockResolvedValue({ success: false, message: "Session expirée" });
    render(
      <MemoryRouter>
        <ProgramChoice user={{ phase: "none" }} refreshUser={vi.fn()} />
      </MemoryRouter>,
    );
    expect(await screen.findByText("Session expirée")).toBeInTheDocument();
  });
});

describe("Mes candidatures — règle « il doit rester une voie »", () => {
  it("interdit de décliner la dernière candidature en cours", async () => {
    renderPage({ apps: [app("A", "Accepted"), app("B", "Refused")], phase: "choosing" });
    fireEvent.click(await screen.findByText("Décliner"));
    expect(screen.getByText("Vous ne pouvez pas décliner votre dernière candidature en cours.")).toBeInTheDocument();
    expect(screen.getByText("Enregistrer mes réponses")).toBeDisabled();
  });

  it("autorise à décliner une admission s'il reste une candidature en attente", async () => {
    renderPage({ apps: [app("A", "Accepted"), app("B", "Pending")], phase: "choosing" });
    fireEvent.click(await screen.findByText("Décliner"));
    expect(screen.queryByText(/dernière candidature en cours/)).not.toBeInTheDocument();
    expect(screen.getByText("Enregistrer mes réponses")).not.toBeDisabled();
  });

  it("un second clic sur le même choix l'annule", async () => {
    renderPage({ apps: [app("A", "Accepted"), app("B", "Pending")], phase: "choosing" });
    const decline = await screen.findByText("Décliner");
    fireEvent.click(decline);
    fireEvent.click(decline);
    expect(screen.getByText("Enregistrer mes réponses")).toBeDisabled();
  });
});

describe("Mes candidatures — envoi des réponses", () => {
  it("envoie les décisions, rafraîchit la session et entre dans l'espace étudiant à la première inscription", async () => {
    respondToApplicationsS.mockResolvedValue({ success: true });
    const { refreshUser } = renderPage({ apps: [app("A", "Accepted"), app("B", "Accepted")], phase: "choosing" });

    fireEvent.click((await screen.findAllByText("Suivre ce programme"))[0]);
    fireEvent.click(screen.getByText("Enregistrer mes réponses"));
    expect(screen.getByText(/Ces réponses sont définitives/)).toBeInTheDocument();
    fireEvent.click(screen.getByText("Oui, confirmer"));

    await waitFor(() => expect(mockNavigate).toHaveBeenCalledWith("/studentspace", { replace: true }));
    expect(respondToApplicationsS).toHaveBeenCalledWith({ decisions: [{ title: "A", status: "Enrolled" }] });
    expect(refreshUser).toHaveBeenCalled();
  });

  it("affiche le message du back si l'envoi est refusé", async () => {
    respondToApplicationsS.mockResolvedValue({ success: false, message: "Admission expirée." });
    renderPage({ apps: [app("A", "Accepted"), app("B", "Pending")], phase: "choosing" });

    fireEvent.click(await screen.findByText("Suivre ce programme"));
    fireEvent.click(screen.getByText("Enregistrer mes réponses"));
    fireEvent.click(screen.getByText("Oui, confirmer"));

    expect(await screen.findByText("Admission expirée.")).toBeInTheDocument();
    expect(mockNavigate).not.toHaveBeenCalled();
  });
});
