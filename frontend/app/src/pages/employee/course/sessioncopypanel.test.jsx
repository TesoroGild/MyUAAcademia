import { render, screen, fireEvent, waitFor, within } from "@testing-library/react";
import { vi } from "vitest";
import SessionCopyPanel from "./sessioncopypanel";
import { copySessionS } from "../../../services/course.service";

vi.mock("../../../services/course.service", () => ({ copySessionS: vi.fn() }));

// Seule Date est simulée : nous sommes le 2 décembre 2026
beforeAll(() => {
  vi.useFakeTimers({ toFake: ["Date"] });
  vi.setSystemTime(new Date(2026, 11, 2));
});
afterAll(() => vi.useRealTimers());
beforeEach(() => vi.clearAllMocks());

const optionTexts = (label) =>
  within(screen.getByLabelText(label))
    .getAllByRole("option")
    .map((o) => o.textContent)
    .filter((t) => t !== "Sélectionner");

const copy = () => {
  fireEvent.click(screen.getByText("Copier les séances"));
  fireEvent.click(screen.getByText("Confirmer"));
};

describe("Copie de session — choix des sessions", () => {
  it("n'offre en arrivée que des sessions préparables, et propose Hiver 2026 → Hiver 2027 par défaut", () => {
    render(<SessionCopyPanel />);
    expect(optionTexts("Session d'arrivée")).toEqual(["Hiver 2027", "Été 2027", "Automne 2027"]);
    expect(screen.getByLabelText("Session de départ")).toHaveValue("Hiver|2026");
    expect(screen.getByLabelText("Session d'arrivée")).toHaveValue("Hiver|2027");
  });

  it("n'offre pas la session d'arrivée comme départ", () => {
    render(<SessionCopyPanel />);
    fireEvent.change(screen.getByLabelText("Session d'arrivée"), { target: { value: "Été|2027" } });
    expect(optionTexts("Session de départ")).not.toContain("Été 2027");
  });

  it("le bouton reste désactivé sans session de départ", () => {
    render(<SessionCopyPanel />);
    fireEvent.change(screen.getByLabelText("Session de départ"), { target: { value: "" } });
    expect(screen.getByText("Copier les séances").closest("button")).toBeDisabled();
  });
});

describe("Copie de session — envoi", () => {
  it("demande une confirmation avant d'envoyer, et l'annulation n'envoie rien", () => {
    render(<SessionCopyPanel />);
    fireEvent.click(screen.getByText("Copier les séances"));
    expect(screen.getByText("Copier les séances de Hiver 2026 vers Hiver 2027 ?")).toBeInTheDocument();
    fireEvent.click(screen.getByText("Annuler"));
    expect(copySessionS).not.toHaveBeenCalled();
  });

  it("envoie les sessions (année en texte), garde les professeurs par défaut, affiche le résumé et recharge", async () => {
    copySessionS.mockResolvedValue({
      success: true,
      copied: 40,
      withoutProfessor: 2,
      skipped: ["INF1070 (Lundi 09:30, CS-2050)"],
    });
    const onCopied = vi.fn();
    render(<SessionCopyPanel onCopied={onCopied} />);
    copy();

    await waitFor(() =>
      expect(copySessionS).toHaveBeenCalledWith({
        fromSession: "Hiver",
        fromYear: "2026",
        toSession: "Hiver",
        toYear: "2027",
        keepProfessors: true,
      }),
    );
    expect(await screen.findByText(/40 séance\(s\) copiée\(s\)/)).toHaveTextContent("dont 2 sans professeur");
    expect(screen.getByText("INF1070 (Lundi 09:30, CS-2050)")).toBeInTheDocument();
    expect(onCopied).toHaveBeenCalledTimes(1);
  });

  it("envoie keepProfessors à false quand la case est décochée", async () => {
    copySessionS.mockResolvedValue({ success: true, copied: 1, withoutProfessor: 0, skipped: [] });
    render(<SessionCopyPanel />);
    fireEvent.click(screen.getByLabelText("Garder les professeurs"));
    copy();
    await waitFor(() => expect(copySessionS).toHaveBeenCalledWith(expect.objectContaining({ keepProfessors: false })));
  });

  it("copied = 0 n'est pas une erreur : tout existait déjà", async () => {
    copySessionS.mockResolvedValue({ success: true, copied: 0, withoutProfessor: 0, skipped: [] });
    const onCopied = vi.fn();
    render(<SessionCopyPanel onCopied={onCopied} />);
    copy();
    expect(await screen.findByText(/toutes les séances existent déjà/)).toBeInTheDocument();
  });

  it.each([
    ["NOTHING_TO_COPY", 404, "Aucune séance dans Hiver 2026."],
    ["TARGET_SESSION_CLOSED", 409, "Hiver 2027 a déjà commencé."],
    ["TARGET_SESSION_TOO_FAR", 409, "Trop loin."],
  ])("%s : affiche le message du back, sans recharger", async (code, status, message) => {
    copySessionS.mockResolvedValue({ success: false, status, code, message });
    const onCopied = vi.fn();
    render(<SessionCopyPanel onCopied={onCopied} />);
    copy();
    expect(await screen.findByText(message)).toBeInTheDocument();
    expect(onCopied).not.toHaveBeenCalled();
  });

  it("affiche un texte de secours si le back n'envoie pas de message", async () => {
    copySessionS.mockResolvedValue({ success: false, code: "NOTHING_TO_COPY", message: "" });
    render(<SessionCopyPanel />);
    copy();
    expect(await screen.findByText(/Aucune séance à copier/)).toBeInTheDocument();
  });
});
