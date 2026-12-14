import { act, render, screen, fireEvent, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import AdmissionForm from "./form";

// ── Mocks ─────────────────────────────────────────────────────────────────────

vi.mock("../../services/program.service", () => ({
  getProgramsS: vi.fn().mockResolvedValue([]),
}));

// On mock les modules qui causent des problèmes dans jsdom
vi.mock("react-datepicker", () => ({
  default: ({ placeholderText, onChange }) => (
    <input placeholder={placeholderText} onChange={(e) => onChange(e.target.value)} />
  ),
}));

// Le formulaire passe `{...field}` à Select, ref comprise : le faux doit accepter une ref (forwardRef),
// comme le vrai, sinon React affiche « Function components cannot be given refs ».
vi.mock("react-select", async () => {
  const { forwardRef } = await vi.importActual("react");
  return {
    default: forwardRef(function FakeSelect({ placeholder }, ref) {
      return <div ref={ref}>{placeholder}</div>;
    }),
  };
});

const mockNavigate = vi.fn();
vi.mock("react-router-dom", async () => {
  const actual = await vi.importActual("react-router-dom");
  return { ...actual, useNavigate: () => mockNavigate };
});

// ── Helper ────────────────────────────────────────────────────────────────────

// Le formulaire charge les programmes au montage : on attend que cette mise à jour soit faite,
// sinon elle arrive après le test (« not wrapped in act »)
const renderForm = async () => {
  const view = render(
    <MemoryRouter>
      <AdmissionForm />
    </MemoryRouter>,
  );
  await act(async () => {});
  return view;
};

beforeEach(() => {
  vi.clearAllMocks();
});

// Les règles du mot de passe sont testées dans utils/passwordRules.test.js

// ─────────────────────────────────────────────────────────────────────────────
describe("AdmissionForm — Rendu initial", () => {
  it("Display form title", async () => {
    await renderForm();
    expect(screen.getByText(/formulaire d'admission/i)).toBeInTheDocument();
  });

  it("Button Coninuer is unable by default", async () => {
    await renderForm();
    expect(screen.getByText(/continuer/i).closest("button")).toBeDisabled();
  });
});

// ─────────────────────────────────────────────────────────────────────────────
describe("AdmissionForm — Validation mot de passe", () => {
  const getPwdInput = () => screen.getByPlaceholderText(/au moins 10 caractères/i);
  const getConfirmInput = () => screen.getByPlaceholderText(/répétez votre mot de passe/i);

  it("Displays the strength indicator when you type in a password", async () => {
    await renderForm();
    fireEvent.change(getPwdInput(), { target: { value: "abc" } });
    expect(screen.getByText("Faible")).toBeInTheDocument();
  });

  it("Displays “Strong” for a valid password", async () => {
    await renderForm();
    fireEvent.change(getPwdInput(), { target: { value: "Secure123!" } });
    expect(screen.getByText("Fort")).toBeInTheDocument();
  });

  it("Displays all validation rules", async () => {
    await renderForm();
    fireEvent.change(getPwdInput(), { target: { value: "a" } });
    expect(screen.getByText("Au moins 10 caractères")).toBeInTheDocument();
    expect(screen.getByText("Au moins une lettre majuscule")).toBeInTheDocument();
    expect(screen.getByText("Au moins un chiffre")).toBeInTheDocument();
    expect(screen.getByText("Au moins un caractère spécial")).toBeInTheDocument();
  });

  it("Displays an error if the passwords do not match", async () => {
    await renderForm();
    fireEvent.change(getPwdInput(), { target: { value: "Secure123!" } });
    fireEvent.change(getConfirmInput(), { target: { value: "Secure456!" } });
    expect(screen.getByText(/ne correspondent pas/i)).toBeInTheDocument();
  });

  it("Displays “Match” if the passwords match", async () => {
    await renderForm();
    fireEvent.change(getPwdInput(), { target: { value: "Secure123!" } });
    fireEvent.change(getConfirmInput(), { target: { value: "Secure123!" } });
    expect(screen.getByText(/correspond/i)).toBeInTheDocument();
  });

  it("Enable the “Continue” button only if the password is valid and confirmed", async () => {
    await renderForm();
    const btn = screen.getByText(/continuer/i).closest("button");

    // Encore disabled avec mdp invalide
    fireEvent.change(getPwdInput(), { target: { value: "abc" } });
    expect(btn).toBeDisabled();

    // Valide mais pas confirmé
    fireEvent.change(getPwdInput(), { target: { value: "Secure123!" } });
    expect(btn).toBeDisabled();

    // Valide et confirmé → enabled
    fireEvent.change(getConfirmInput(), { target: { value: "Secure123!" } });
    expect(btn).not.toBeDisabled();
  });
});

// ─────────────────────────────────────────────────────────────────────────────
describe("AdmissionForm — Toggle visibilité mot de passe", () => {
  it("The password is hidden by default", async () => {
    await renderForm();
    expect(screen.getByPlaceholderText(/au moins 10 caractères/i)).toHaveAttribute("type", "password");
  });

  it("The password becomes visible when you click the icon", async () => {
    await renderForm();
    // On cherche le bouton toggle par son rôle dans le bon conteneur
    const toggleBtns = screen.getAllByRole("button", { name: "" });
    fireEvent.click(toggleBtns[0]);
    expect(screen.getByPlaceholderText(/au moins 10 caractères/i)).toHaveAttribute("type", "text");
  });
});

// ─────────────────────────────────────────────────────────────────────────────
describe("AdmissionForm — Validation upload fichier", () => {
  it("Displays a warning if the file is larger than 5 MB", async () => {
    await renderForm();

    const fileInput = screen.getByLabelText(/relevés scolaires/i);

    // On crée un faux fichier de 3Mo — File est disponible dans jsdom
    const bigFile = new File(["x".repeat(6 * 1024 * 1024)], "transcript.pdf", {
      type: "application/pdf",
    });
    Object.defineProperty(bigFile, "size", { value: 6 * 1024 * 1024 });

    fireEvent.change(fileInput, { target: { files: [bigFile] } });

    await waitFor(() => {
      expect(screen.getByText(/dépasse 5 Mo/i)).toBeInTheDocument();
    });
  });
});

// ─────────────────────────────────────────────────────────────────────────────
describe("AdmissionForm — Navigation", () => {
  it("The return button call navigate(-1)", async () => {
    await renderForm();
    fireEvent.click(screen.getByText(/retour/i));
    expect(mockNavigate).toHaveBeenCalledWith(-1);
  });
});
