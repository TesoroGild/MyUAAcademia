// Montant saisi dans la fenêtre de paiement : « 250 », « 250,5 », « 250.50 ».
// Règles : supérieur à 0, au plus le solde dû, 2 décimales au plus.
export const parsePaymentAmount = (text, due) => {
  const raw = String(text ?? "").trim();
  if (!raw) return { value: null, error: "Indiquez un montant." };
  if (!/^\d+([.,]\d{1,2})?$/.test(raw)) return { value: null, error: "Montant invalide (ex. 250,50)." };
  const value = Number(raw.replace(",", "."));
  if (value <= 0) return { value: null, error: "Le montant doit être supérieur à 0." };
  // Comparaison en cents : évite les erreurs d'arrondi des nombres à virgule
  if (Math.round(value * 100) > Math.round(due * 100))
    return { value: null, error: `Le montant ne peut pas dépasser le solde dû (${due.toFixed(2)} $).` };
  return { value, error: null };
};
