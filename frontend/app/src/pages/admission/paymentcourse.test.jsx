import { act, fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import PaymentCourse from "./paymentcourse";
import { payBill } from "../../services/bill.service";

vi.mock("../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../services/bill.service", () => ({ payBill: vi.fn() }));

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

const renderPage = () =>
  render(
    <MemoryRouter initialEntries={[{ pathname: "/payment/courses", state: { billToDisplay: { ...BILL } } }]}>
      <PaymentCourse user={{ firstName: "Wei" }} />
    </MemoryRouter>,
  );

const submit = () => act(async () => fireEvent.submit(screen.getByText("Payer").closest("form")));

describe("Paiement d'une facture", () => {
  it("un refus ne compte pas le paiement : un nouvel essai envoie le même montant", async () => {
    payBill.mockResolvedValue({
      success: false,
      status: 404,
      message: "Aucune facture pour cette session et cette année.",
    });
    renderPage();

    await submit();
    expect(await screen.findByText("Aucune facture pour cette session et cette année.")).toBeInTheDocument();
    await submit();

    expect(payBill).toHaveBeenCalledTimes(2);
    expect(payBill.mock.calls.map(([b]) => b.amountPaid)).toEqual([600, 600]);
    expect(payBill.mock.calls[0][0]).toMatchObject({ sessionStudy: "Hiver", yearStudy: 2027 });
  });
});
