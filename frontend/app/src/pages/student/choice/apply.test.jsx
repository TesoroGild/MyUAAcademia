import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import ApplyPrograms from "./apply";
import { applyToProgramsS, getMyApplicationsS, getProgramsS } from "../../../services/program.service";

vi.mock("../../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../../services/program.service", () => ({
  getProgramsS: vi.fn(),
  getMyApplicationsS: vi.fn(),
  applyToProgramsS: vi.fn(),
}));
// Le formulaire de carte n'est pas ce qu'on teste : un bouton qui déclenche onPay suffit
vi.mock("../../../components/payment", () => ({
  default: ({ total, onPay }) => <button onClick={onPay}>Payer {total} $</button>,
}));
// react-select remplacé par une liste de boutons, en respectant isOptionDisabled
vi.mock("react-select", () => ({
  default: ({ options, value, onChange, isOptionDisabled }) => (
    <div>
      {options.map((o) => (
        <button key={o.value} disabled={isOptionDisabled?.(o)} onClick={() => onChange([...value, o])}>
          {o.label}
        </button>
      ))}
    </div>
  ),
}));

const mockNavigate = vi.fn();
vi.mock("react-router-dom", async () => {
  const actual = await vi.importActual("react-router-dom");
  return { ...actual, useNavigate: () => mockNavigate };
});

const ALL = [
  { title: "INF", grade: "Bachelor", programName: "Informatique" },
  { title: "MAT", grade: "Master", programName: "Mathématiques" },
  { title: "BIO", grade: "BTS", programName: "Biologie" },
];

const renderPage = (mine, refreshUser = vi.fn().mockResolvedValue(true)) => {
  getProgramsS.mockResolvedValue(ALL);
  getMyApplicationsS.mockResolvedValue({ success: true, programs: mine });
  render(
    <MemoryRouter>
      <ApplyPrograms user={{ firstName: "T", phase: "none" }} refreshUser={refreshUser} />
    </MemoryRouter>,
  );
  return { refreshUser };
};

beforeEach(() => vi.clearAllMocks());

describe("Postuler — choix des programmes", () => {
  it("ne propose jamais un programme déjà demandé, même refusé", async () => {
    renderPage([{ title: "INF", status: "Refused" }]);
    expect(await screen.findByText(/MAT \| Master/)).toBeInTheDocument();
    expect(screen.queryByText(/INF \|/)).not.toBeInTheDocument();
  });

  it("affiche le libellé français du grade", async () => {
    renderPage([]);
    expect(await screen.findByText("INF | Baccalauréat : Informatique")).toBeInTheDocument();
  });

  it("calcule les places restantes à partir des candidatures en cours", async () => {
    renderPage([
      { title: "X", status: "Pending" },
      { title: "Y", status: "Enrolled" },
      { title: "Z", status: "Declined" },
    ]);
    expect(await screen.findByText(/Il vous reste 1 candidature possible\./)).toBeInTheDocument();
  });

  it("bloque la sélection une fois les places atteintes", async () => {
    renderPage([
      { title: "X", status: "Pending" },
      { title: "Y", status: "Accepted" },
    ]);
    fireEvent.click(await screen.findByText(/INF \|/));
    expect(screen.getByText(/MAT \|/)).toBeDisabled();
    expect(screen.getByText("Total : 120 $ (1 × 120 $)")).toBeInTheDocument();
  });

  it("explique qu'on ne peut plus postuler avec 3 candidatures en cours", async () => {
    renderPage([
      { title: "X", status: "Pending" },
      { title: "Y", status: "Accepted" },
      { title: "Z", status: "Enrolled" },
    ]);
    expect(await screen.findByText(/Vous avez déjà 3 candidatures en cours/)).toBeInTheDocument();
  });
});

describe("Postuler — paiement et envoi", () => {
  it("envoie les titres choisis, rafraîchit la session puis revient à Mes candidatures", async () => {
    applyToProgramsS.mockResolvedValue({ success: true });
    const { refreshUser } = renderPage([]);
    fireEvent.click(await screen.findByText(/INF \|/));
    fireEvent.click(screen.getByText(/MAT \|/));
    fireEvent.click(screen.getByText("Continuer vers le paiement"));
    fireEvent.click(screen.getByText("Payer 240 $"));

    await waitFor(() => expect(mockNavigate).toHaveBeenCalledWith("/applications", { replace: true }));
    expect(applyToProgramsS).toHaveBeenCalledWith(["INF", "MAT"]);
    expect(refreshUser).toHaveBeenCalled();
  });

  it("revient à la sélection avec le message du back en cas de refus (409)", async () => {
    applyToProgramsS.mockResolvedValue({ success: false, message: "Candidature déjà existante." });
    renderPage([]);
    fireEvent.click(await screen.findByText(/INF \|/));
    fireEvent.click(screen.getByText("Continuer vers le paiement"));
    fireEvent.click(screen.getByText("Payer 120 $"));

    expect(await screen.findByText("Candidature déjà existante.")).toBeInTheDocument();
    expect(screen.getByText("Continuer vers le paiement")).toBeInTheDocument();
    expect(mockNavigate).not.toHaveBeenCalled();
  });
});
