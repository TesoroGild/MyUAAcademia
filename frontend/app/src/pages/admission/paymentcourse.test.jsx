import { act, fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes, useLocation } from "react-router-dom";
import { vi } from "vitest";
import PaymentCourse from "./paymentcourse";
import { payBill } from "../../services/bill.service";

vi.mock("../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../services/bill.service", () => ({ payBill: vi.fn() }));

// Total 800 $, déjà payé 100 $ : solde dû 700 $
const BILL = {
  sessionStudy: "Hiver",
  yearStudy: 2027,
  permanentCode: "CHEW7758200122",
  amountPaid: 100,
  amount: 800,
  generalExpenses: 0,
  sportsAdministrationFees: 0,
  dentalInsurance: 0,
  insuranceFees: 0,
  refundsAndAdjustments: 0,
  dateOfIssue: "2026-12-01T10:00:00Z",
  deadLine: "2027-01-20T10:00:00Z",
};

// Page des factures factice : affiche le message transmis au retour du paiement
const BillsStub = () => <p>Factures — {useLocation().state?.paymentMessage}</p>;

const renderPage = (bill = BILL) =>
  render(
    <MemoryRouter initialEntries={[{ pathname: "/payment/courses", state: { billToDisplay: { ...bill } } }]}>
      <Routes>
        <Route path="/payment/courses" element={<PaymentCourse user={{ firstName: "Wei" }} />} />
        <Route path="/bill/courses" element={<BillsStub />} />
      </Routes>
    </MemoryRouter>,
  );

const openDialog = () => fireEvent.click(screen.getByRole("button", { name: "Payer (démo)" }));
const typeAmount = (value) => fireEvent.change(screen.getByLabelText("Montant ($)"), { target: { value } });
const confirm = () => act(async () => fireEvent.click(screen.getByRole("button", { name: "Confirmer le paiement" })));

beforeEach(() => vi.clearAllMocks());

describe("Paiement — démo sans données de carte", () => {
  it("les champs de carte sont désactivés : rien ne peut y être saisi par erreur", () => {
    renderPage();
    for (const id of ["full_name", "card-number-input", "card-expiration-input", "cvv-input"])
      expect(document.getElementById(id)).toBeDisabled();
    expect(screen.getByRole("button", { name: "Payer (démo)" })).toBeEnabled();
  });

  it("affiche le détail de la facture et le solde dû (total − déjà payé)", () => {
    renderPage();
    expect(screen.getByText("Facture Hiver 2027")).toBeInTheDocument();
    expect(screen.getByText("Solde dû").nextSibling).toHaveTextContent("700.00 $");
    expect(screen.getByText("Déjà payé").nextSibling).toHaveTextContent("− 100.00 $");
    expect(screen.getByText(/À payer avant le 20 janvier 2027/)).toBeInTheDocument();
  });

  it("facture déjà réglée : le bouton est désactivé", () => {
    renderPage({ ...BILL, amountPaid: 800 });
    expect(screen.getByRole("button", { name: "Facture réglée" })).toBeDisabled();
  });
});

describe("Paiement — fenêtre « Combien voulez-vous payer ? »", () => {
  it("refuse plus que le solde dû, et n'envoie rien", async () => {
    renderPage();
    openDialog();
    expect(screen.getByRole("dialog")).toHaveTextContent("Solde dû : 700.00 $");
    typeAmount("700,01");
    fireEvent.blur(screen.getByLabelText("Montant ($)"));
    expect(screen.getByText("Le montant ne peut pas dépasser le solde dû (700.00 $).")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Confirmer le paiement" })).toBeDisabled();
    expect(payBill).not.toHaveBeenCalled();
  });

  it("succès : envoie déjà payé + montant, puis revient aux factures avec le message du back", async () => {
    payBill.mockResolvedValue({ success: true, message: "Paiement enregistré." });
    renderPage();
    openDialog();
    typeAmount("250,50");
    await confirm();

    expect(payBill).toHaveBeenCalledWith(expect.objectContaining({ amountPaid: 350.5, yearStudy: 2027 }));
    expect(await screen.findByText("Factures — Paiement enregistré.")).toBeInTheDocument();
  });

  it("le solde entier est accepté", async () => {
    payBill.mockResolvedValue({ success: true, message: "Paiement enregistré." });
    renderPage();
    openDialog();
    typeAmount("700");
    await confirm();
    expect(payBill.mock.calls[0][0].amountPaid).toBe(800);
  });

  it("refus : la fenêtre reste ouverte avec le message du back, et un nouvel essai envoie le même montant", async () => {
    payBill.mockResolvedValue({
      success: false,
      status: 404,
      message: "Aucune facture pour cette session et cette année.",
    });
    renderPage();
    openDialog();
    typeAmount("250,50");
    await confirm();
    expect(screen.getByRole("alert")).toHaveTextContent("Aucune facture pour cette session et cette année.");
    await confirm();
    expect(payBill.mock.calls.map(([b]) => b.amountPaid)).toEqual([350.5, 350.5]);
  });

  it("Annuler ferme la fenêtre sans rien envoyer", () => {
    renderPage();
    openDialog();
    fireEvent.click(screen.getByRole("button", { name: "Annuler" }));
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(payBill).not.toHaveBeenCalled();
  });
});
