import { act, render, screen, fireEvent, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import ResetPassword from "./resetpassword";
import {
  modifyPasswordS,
  modifyPassword1S,
  verifyUser1ForResetS,
  verifyUserForResetS,
} from "../../services/auth.service";

vi.mock("../../services/auth.service", () => ({
  verifyUserForResetS: vi.fn(),
  verifyUser1ForResetS: vi.fn(),
  modifyPasswordS: vi.fn(),
  modifyPassword1S: vi.fn(),
}));

const renderReset = (user, search = "") =>
  render(
    <MemoryRouter initialEntries={[`/resetpwd${search}`]}>
      <ResetPassword user={user} />
    </MemoryRouter>,
  );

const fillNewPassword = (pwd = "Nouveau123!") => {
  fireEvent.change(screen.getByLabelText("Nouveau mot de passe"), { target: { value: pwd } });
  fireEvent.change(screen.getByLabelText("Confirmer le mot de passe"), { target: { value: pwd } });
  fireEvent.click(screen.getByText("Réinitialiser mon mot de passe"));
};

beforeEach(() => vi.clearAllMocks());

describe("Mot de passe — utilisateur connecté", () => {
  it("étudiant : prend le code permanent de la session et la route étudiant", async () => {
    modifyPassword1S.mockResolvedValue({ success: true });
    renderReset({ userRole: "Student", permanentCode: "ABCD12345678", firstName: "A" });
    fillNewPassword();
    await waitFor(() =>
      expect(modifyPassword1S).toHaveBeenCalledWith({ userCode: "ABCD12345678", newPwd: "Nouveau123!" }),
    );
    expect(modifyPasswordS).not.toHaveBeenCalled();
  });

  it("employé : prend son code employé et la route employé", async () => {
    modifyPasswordS.mockResolvedValue({ success: true });
    renderReset({ userRole: "Professor", userCode: "EMPL00000001", firstName: "B" });
    fillNewPassword();
    await waitFor(() =>
      expect(modifyPasswordS).toHaveBeenCalledWith({ userCode: "EMPL00000001", newPwd: "Nouveau123!" }),
    );
  });

  it("admin connecté : pas de formulaire, il est renvoyé vers l'administrateur du système", () => {
    renderReset({ userRole: "Admin", userCode: "emp1", firstName: "Emma" });
    expect(screen.getByText(/Contactez l'administrateur du système/)).toBeInTheDocument();
    expect(screen.queryByLabelText("Nouveau mot de passe")).not.toBeInTheDocument();
  });

  it("refuse un mot de passe de moins de 10 caractères", () => {
    renderReset({ userRole: "Student", permanentCode: "X" });
    fireEvent.change(screen.getByLabelText("Nouveau mot de passe"), { target: { value: "Court1!" } });
    fireEvent.change(screen.getByLabelText("Confirmer le mot de passe"), { target: { value: "Court1!" } });
    expect(screen.getByText("Réinitialiser mon mot de passe")).toBeDisabled();
  });
});

describe("Mot de passe oublié — non connecté", () => {
  const identify = () => {
    fireEvent.change(screen.getByLabelText("Code utilisateur"), { target: { value: "CODE" } });
    fireEvent.change(screen.getByLabelText("Email personnel"), { target: { value: "a@b.c" } });
    fireEvent.click(screen.getByText("Vérifier mon identité"));
  };

  it("utilise la vérification étudiant avec ?role=student", async () => {
    verifyUser1ForResetS.mockResolvedValue({ success: true, user: { firstName: "A" } });
    renderReset(null, "?role=student");
    identify();
    await waitFor(() => expect(verifyUser1ForResetS).toHaveBeenCalledWith({ code: "CODE", email: "a@b.c" }));
    expect(await screen.findByLabelText("Nouveau mot de passe")).toBeInTheDocument();
  });

  it("garde affiché le refus d'un compte admin", async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true });
    const message = "Le mot de passe d'un compte admin ne se réinitialise pas par « Mot de passe oublié ».";
    verifyUserForResetS.mockResolvedValue({ success: false, status: 403, code: "FORBIDDEN_ROLE", message });
    renderReset(null, "?role=employee");
    identify();
    expect(await screen.findByText(message)).toBeInTheDocument();
    act(() => vi.advanceTimersByTime(6000));
    expect(screen.getByText(message)).toBeInTheDocument();
    expect(screen.getByLabelText("Code utilisateur")).toBeInTheDocument(); // reste à l'étape 1
    vi.useRealTimers();
  });

  it("utilise la vérification employé par défaut et affiche le message d'erreur", async () => {
    verifyUserForResetS.mockResolvedValue({ success: false, message: "Utilisateur non trouvé" });
    renderReset(null, "?role=employee");
    identify();
    expect(await screen.findByText("Utilisateur non trouvé")).toBeInTheDocument();
  });
});
