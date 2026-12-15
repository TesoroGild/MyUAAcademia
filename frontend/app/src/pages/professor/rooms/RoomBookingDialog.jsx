import { useState } from "react";
import { BOOKING_REASONS, todayInputValue, validateBooking } from "../../../utils/roomBooking.util";

const INPUT =
  "block w-full rounded-lg border border-slate-300 p-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-blue-700";

const FieldError = ({ id, message }) => (
  <p id={id} className="mt-1 min-h-4 text-xs text-red-600">
    {message ?? ""}
  </p>
);

// Formulaire de réservation d'une salle (labo, examen…). Démo : la demande n'est pas envoyée,
// onSubmit sert seulement à prévenir la page qu'elle doit afficher l'avertissement.
const RoomBookingDialog = ({ room, onSubmit, onCancel }) => {
  const [form, setForm] = useState({ date: "", start: "", end: "", reason: "", comment: "" });
  const [submitted, setSubmitted] = useState(false);
  const errors = validateBooking(form);
  const shown = submitted ? errors : {};
  const set = (field) => (e) => setForm((f) => ({ ...f, [field]: e.target.value }));

  const submit = (e) => {
    e.preventDefault();
    setSubmitted(true);
    if (Object.keys(errors).length === 0) onSubmit(form);
  };

  const field = (id, label, input, error) => (
    <div>
      <label htmlFor={id} className="mb-1 block text-sm font-medium text-slate-700">
        {label}
      </label>
      {input}
      <FieldError id={`${id}-error`} message={error} />
    </div>
  );
  const a11y = (id, error) => ({ id, "aria-invalid": error ? "true" : "false", "aria-describedby": `${id}-error` });

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4">
      <form
        role="dialog"
        aria-modal="true"
        aria-labelledby="booking-dialog-title"
        onSubmit={submit}
        noValidate
        className="w-full max-w-md rounded-xl bg-white p-6 shadow-xl flex flex-col gap-3"
      >
        <div>
          <h3 id="booking-dialog-title" className="text-base font-semibold text-slate-900">
            Réserver la salle <span className="font-mono">{room.classeName}</span>
          </h3>
          <p className="text-xs text-slate-500 mt-1">
            {room.typeOfClasse} · {room.capacity} places
          </p>
        </div>

        {field(
          "booking-date",
          "Date",
          <input
            type="date"
            min={todayInputValue()}
            value={form.date}
            onChange={set("date")}
            className={INPUT}
            {...a11y("booking-date", shown.date)}
          />,
          shown.date,
        )}

        <div className="grid grid-cols-2 gap-3">
          {field(
            "booking-start",
            "Début",
            <input
              type="time"
              value={form.start}
              onChange={set("start")}
              className={INPUT}
              {...a11y("booking-start", shown.start)}
            />,
            shown.start,
          )}
          {field(
            "booking-end",
            "Fin",
            <input
              type="time"
              value={form.end}
              onChange={set("end")}
              className={INPUT}
              {...a11y("booking-end", shown.end)}
            />,
            shown.end,
          )}
        </div>

        {field(
          "booking-reason",
          "Motif",
          <select
            value={form.reason}
            onChange={set("reason")}
            className={`${INPUT} bg-white`}
            {...a11y("booking-reason", shown.reason)}
          >
            <option value="">Choisir…</option>
            {BOOKING_REASONS.map((r) => (
              <option key={r} value={r}>
                {r}
              </option>
            ))}
          </select>,
          shown.reason,
        )}

        <div>
          <label htmlFor="booking-comment" className="mb-1 block text-sm font-medium text-slate-700">
            Commentaire <span className="font-normal text-slate-400">(facultatif)</span>
          </label>
          <textarea
            id="booking-comment"
            rows={2}
            value={form.comment}
            onChange={set("comment")}
            placeholder="ex. examen final, 35 étudiants"
            className={INPUT}
          />
        </div>

        <div className="flex justify-end gap-2 pt-1">
          <button
            type="button"
            onClick={onCancel}
            className="rounded-lg border border-slate-200 px-4 py-2 text-sm text-slate-600 hover:bg-slate-50"
          >
            Annuler
          </button>
          <button
            type="submit"
            className="flex items-center gap-2 rounded-lg bg-blue-800 px-4 py-2 text-sm font-medium text-white hover:bg-blue-900"
          >
            Envoyer la demande
            <span className="rounded bg-white/20 px-1.5 py-0.5 text-[10px] font-semibold uppercase tracking-wide">
              Démo
            </span>
          </button>
        </div>
      </form>
    </div>
  );
};

export default RoomBookingDialog;
