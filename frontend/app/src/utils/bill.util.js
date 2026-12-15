export const calcTotal = (bill) => {
  if (!bill) return 0;
  let t = 0;
  t += bill.generalExpenses || 0;
  t += bill.sportsAdministrationFees || 0;
  t += bill.dentalInsurance || 0;
  t += bill.insuranceFees || 0;
  t += bill.amount || 0;
  t -= bill.refundsAndAdjustments || 0;
  return t;
};

// Reste à payer d'une facture
export const restToPayOf = (bill) => calcTotal(bill) - (bill?.amountPaid || 0);

// Onglet ouvert par défaut : la session la plus récente qui a une facture à payer, sinon la session courante.
// tabs : sessions affichées ({ session, year }), dans l'ordre chronologique.
export const defaultBillTab = (tabs, bills, current) => {
  const unpaid = [...tabs]
    .reverse()
    .find((t) =>
      (bills ?? []).some(
        (b) => String(b.yearStudy) === String(t.year) && b.sessionStudy === t.session && restToPayOf(b) > 0,
      ),
    );
  return unpaid ?? tabs.find((t) => t.session === current.session && t.year === current.year) ?? tabs[tabs.length - 1];
};
