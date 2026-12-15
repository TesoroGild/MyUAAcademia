import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import Bill from "./bill";
import { calcTotal } from "../../utils/bill.util";

// ── Mocks ────────────────────────────────────────────────────────────────────

// On mock Sidebar car c'est une dépendance externe qui n'est pas ce qu'on teste
vi.mock("../sidebar/sidebar", () => ({
  default: () => <div data-testid="sidebar" />,
}));

// On mock les services API pour ne pas faire de vrais appels réseau
vi.mock("../../services/bill.service", () => ({
  getStudentBillsS: vi.fn(),
}));

vi.mock("../../services/course.service", () => ({
  getSessionCoursePriceS: vi.fn(),
}));

import { getStudentBillsS } from "../../services/bill.service";
import { getSessionCoursePriceS } from "../../services/course.service";

// ── Date figée ───────────────────────────────────────────────────────────────
// Les onglets dépendent de la date du jour : on la fixe au 10 mars 2026 (session Hiver 2026).
// Onglets attendus : Automne 2025, Hiver 2026 et Été 2026 (déjà ouverte à l'inscription).
// Seule Date est simulée (pas les timers).
beforeAll(() => {
  vi.useFakeTimers({ toFake: ["Date"] });
  vi.setSystemTime(new Date(2026, 2, 10));
});
afterAll(() => vi.useRealTimers());

// ── Données de test (fixtures) ────────────────────────────────────────────────
// En entreprise on appelle ça des "fixtures" ou "stubs"
const mockUser = { permanentCode: "ABC12345" };

const mockBillUnpaid = {
  yearStudy: "2026",
  sessionStudy: "Hiver",
  dateOfIssue: "2024-01-15",
  deadLine: "2024-02-15",
  amount: 800,
  generalExpenses: 50,
  sportsAdministrationFees: 30,
  dentalInsurance: 20,
  insuranceFees: 25,
  refundsAndAdjustments: 0,
  amountPaid: 0,
};

const mockBillPaid = {
  ...mockBillUnpaid,
  yearStudy: "2025",
  sessionStudy: "Automne",
  amountPaid: 925,
};

const mockCourses = [
  { sigle: "INF101", courseName: "Intro à la prog", price: 400 },
  { sigle: "MAT201", courseName: "Algèbre", price: 400 },
];

// ── Helper render ─────────────────────────────────────────────────────────────
const renderBill = () =>
  render(
    <MemoryRouter>
      <Bill user={mockUser} />
    </MemoryRouter>,
  );

// Rendu complet : factures, puis cours de la facture affichée (deux chargements en chaîne).
// Les tests qui vérifient l'état initial attendent la fin des deux, sinon ils se terminent avant
// (« not wrapped in act »)
const renderBillLoaded = async () => {
  renderBill();
  await screen.findByText(/INF101/);
};

beforeEach(() => {
  vi.clearAllMocks();
  getStudentBillsS.mockResolvedValue([mockBillUnpaid, mockBillPaid]);
  getSessionCoursePriceS.mockResolvedValue({ success: true, courses: mockCourses });
});

// ─────────────────────────────────────────────────────────────────────────────
describe("Bill — Chargement initial", () => {
  it("Display loader during loading", async () => {
    // On retarde la réponse pour voir le loader
    getStudentBillsS.mockImplementation(
      () => new Promise((resolve) => setTimeout(() => resolve([mockBillUnpaid]), 100)),
    );
    renderBill();
    expect(screen.getByText("Chargement...")).toBeInTheDocument();
  });

  it("Call getStudentBillsS with the right permanentCode", async () => {
    renderBill();
    await waitFor(() => {
      expect(getStudentBillsS).toHaveBeenCalledWith("ABC12345");
    });
  });
});

// ─────────────────────────────────────────────────────────────────────────────
describe("Bill — Onglets de session", () => {
  it("Displays the 3 most recent sessions, including the one open to registration", async () => {
    await renderBillLoaded();
    const tabs = ["Automne 2025", "Hiver 2026", "Été 2026"].map((label) => screen.getByText(label));
    // dans l'ordre chronologique
    expect(tabs[0].compareDocumentPosition(tabs[2]) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(screen.queryByText("Été 2025")).not.toBeInTheDocument();
  });

  it("The current session is active by default", async () => {
    renderBill();
    await waitFor(() => {
      expect(screen.getByText("Hiver 2026").className).toContain("bg-blue-800");
    });
  });

  it("Opens the most recent unpaid bill: the session open to registration", async () => {
    getStudentBillsS.mockResolvedValue([mockBillUnpaid, { ...mockBillUnpaid, sessionStudy: "Été" }]);
    renderBill();
    await waitFor(() => {
      expect(screen.getByText("Été 2026").className).toContain("bg-blue-800");
    });
    expect(screen.getByText("Hiver 2026").className).not.toContain("bg-blue-800");
  });

  it("Everything paid: stays on the current session", async () => {
    getStudentBillsS.mockResolvedValue([{ ...mockBillUnpaid, sessionStudy: "Été", amountPaid: 925 }]);
    renderBill();
    await waitFor(() => expect(getStudentBillsS).toHaveBeenCalled());
    await screen.findByText(/aucune facture pour la session Hiver 2026/i);
    expect(screen.getByText("Hiver 2026").className).toContain("bg-blue-800");
  });

  it("Displays the courses of the bill (they used to be emptied)", async () => {
    renderBill();
    expect(await screen.findByText(/INF101/)).toBeInTheDocument();
    expect(getSessionCoursePriceS).toHaveBeenCalledWith({
      permanentCode: "ABC12345",
      yearCourse: "2026",
      sessionCourse: "Hiver",
    });
  });

  it("Dipslay bill Hiver after loading", async () => {
    renderBill();
    // waitFor attend que le DOM se mette à jour après l'appel API async
    await waitFor(() => {
      expect(screen.getByText("Payer cette facture")).toBeInTheDocument();
    });
  });

  it("Display a blank message if there are no invoices for session Été", async () => {
    renderBill();
    await waitFor(() => screen.getByText("Payer cette facture"));

    fireEvent.click(screen.getByText("Été 2026"));

    await waitFor(() => {
      expect(screen.getByText(/aucune facture pour la session Été 2026/i)).toBeInTheDocument();
    });
  });
});

// ─────────────────────────────────────────────────────────────────────────────
describe("Bill — Statut de paiement", () => {
  it("Dipslay a red banner if the invoice is unpaid", async () => {
    renderBill();
    await waitFor(() => {
      expect(screen.getByText(/paiement dû avant le/i)).toBeInTheDocument();
    });
  });

  it("Dispaly Payer button if the invoice is unpaid", async () => {
    renderBill();
    await waitFor(() => {
      expect(screen.getByText("Payer cette facture")).toBeInTheDocument();
    });
  });

  it("Dipslay a green banner if the invoice has been paid", async () => {
    // On met seulement la facture payée (session Automne)
    getStudentBillsS.mockResolvedValue([mockBillPaid]);
    renderBill();

    // On clique sur Automne pour afficher la facture payée
    await waitFor(() => screen.getByText("Automne 2025"));
    fireEvent.click(screen.getByText("Automne 2025"));

    await waitFor(() => {
      expect(screen.getByText(/facture réglée/i)).toBeInTheDocument();
    });
  });

  it("Dont display Payer button if the invoice has been paid", async () => {
    getStudentBillsS.mockResolvedValue([mockBillPaid]);
    renderBill();

    await waitFor(() => screen.getByText("Automne 2025"));
    fireEvent.click(screen.getByText("Automne 2025"));

    await waitFor(() => {
      expect(screen.queryByText("Payer cette facture")).not.toBeInTheDocument();
    });
  });
});

// ─────────────────────────────────────────────────────────────────────────────
describe("Bill — retour du paiement", () => {
  it("affiche le message de succès transmis par la page de paiement", async () => {
    render(
      <MemoryRouter initialEntries={[{ pathname: "/bill/courses", state: { paymentMessage: "Paiement enregistré." } }]}>
        <Bill user={mockUser} />
      </MemoryRouter>,
    );
    expect(await screen.findByRole("status")).toHaveTextContent("Paiement enregistré.");
  });
});

describe("Bill — Chargement refusé", () => {
  it("affiche le message du back au lieu d'une liste vide", async () => {
    getStudentBillsS.mockResolvedValue({ success: false, status: 404, message: "Étudiant introuvable." });
    renderBill();
    expect(await screen.findByRole("alert")).toHaveTextContent("Étudiant introuvable.");
  });
});

describe("Bill — Historique", () => {
  it("The history is hidden by default", async () => {
    await renderBillLoaded();
    expect(screen.queryByText("Aucune facture trouvée.")).not.toBeInTheDocument();
  });

  it("The history is displayed on the first click", async () => {
    getStudentBillsS.mockResolvedValue([]);
    renderBill();

    await waitFor(() => screen.getByText("Historique de toutes mes factures"));
    fireEvent.click(screen.getByText("Historique de toutes mes factures"));

    expect(screen.getByText("Aucune facture trouvée.")).toBeInTheDocument();
  });

  it("The history closes on the second click", async () => {
    getStudentBillsS.mockResolvedValue([]);
    renderBill();

    await waitFor(() => screen.getByText("Historique de toutes mes factures"));
    fireEvent.click(screen.getByText("Historique de toutes mes factures"));
    fireEvent.click(screen.getByText("Historique de toutes mes factures"));

    expect(screen.queryByText("Aucune facture trouvée.")).not.toBeInTheDocument();
  });
});

// ─────────────────────────────────────────────────────────────────────────────
describe("calcTotal — Logique de calcul", () => {
  it("Correctly calculates the total without refunds", () => {
    const bill = {
      amount: 800,
      generalExpenses: 50,
      sportsAdministrationFees: 30,
      dentalInsurance: 20,
      insuranceFees: 25,
      refundsAndAdjustments: 0,
    };

    expect(calcTotal(bill)).toBe(925);
  });

  it("déduit correctement les remboursements", () => {
    const bill = { ...mockBillUnpaid, refundsAndAdjustments: 100 };
    expect(calcTotal(bill)).toBe(825);
  });
});
