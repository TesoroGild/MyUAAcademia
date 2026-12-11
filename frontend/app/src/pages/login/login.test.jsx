import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import Login from "./login";
import { demoLoginS, employeeLogin, userLogin } from "../../services/auth.service";

vi.mock("../../services/auth.service", () => ({
  demoLoginS: vi.fn(),
  employeeLogin: vi.fn(),
  userLogin: vi.fn(),
}));
vi.mock("flowbite-react", () => ({
  Toast: ({ children }) => <div role="alert">{children}</div>,
  ToastToggle: () => null,
  Avatar: () => null,
}));

const mockNavigate = vi.fn();
vi.mock("react-router-dom", async () => {
  const actual = await vi.importActual("react-router-dom");
  return { ...actual, useNavigate: () => mockNavigate };
});

const renderLogin = (type, state) => {
  const onLogin = vi.fn();
  render(
    <MemoryRouter initialEntries={[{ pathname: `/login/${type}`, state }]}>
      <Login type={type} onLogin={onLogin} />
    </MemoryRouter>,
  );
  return { onLogin };
};

const submit = (code = "CODE123", pwd = "Secret123!") => {
  fireEvent.change(screen.getByLabelText(/code employé|matricule/i), { target: { value: code } });
  fireEvent.change(screen.getByLabelText("Mot de passe"), { target: { value: pwd } });
  fireEvent.click(screen.getByText("Se connecter"));
};

beforeEach(() => vi.clearAllMocks());

describe("Login — redirection selon le rôle", () => {
  it.each([
    ["Admin", "/adminspace"],
    ["Director", "/adminspace"],
    ["Secretary", "/adminspace"],
    ["Professor", "/professorspace"],
  ])("employé %s → %s", async (userRole, path) => {
    employeeLogin.mockResolvedValue({ success: true, userConnected: { userRole } });
    const { onLogin } = renderLogin("employee");
    submit();
    await waitFor(() => expect(mockNavigate).toHaveBeenCalledWith(path, { replace: true }));
    expect(onLogin).toHaveBeenCalledWith({ userRole });
  });

  it("étudiant → /studentspace, avec permanentCode dans la requête", async () => {
    userLogin.mockResolvedValue({ success: true, userConnected: { userRole: "Student" } });
    renderLogin("user".replace("user", "student"));
    submit("ABCD12345678", "Secret123!");
    await waitFor(() => expect(mockNavigate).toHaveBeenCalledWith("/studentspace", { replace: true }));
    expect(userLogin).toHaveBeenCalledWith({ permanentCode: "ABCD12345678", pwd: "Secret123!" });
  });

  it("revient à la page demandée avant le refus d'accès (from)", async () => {
    employeeLogin.mockResolvedValue({ success: true, userConnected: { userRole: "Admin" } });
    renderLogin("employee", { from: { pathname: "/employee/student/list" } });
    submit();
    await waitFor(() => expect(mockNavigate).toHaveBeenCalledWith("/employee/student/list", { replace: true }));
  });

  it("pré-remplit le code permanent reçu de la page de confirmation", () => {
    renderLogin("student", { code: "NEWC12345678" });
    expect(screen.getByLabelText(/matricule/i)).toHaveValue("NEWC12345678");
  });
});

describe("Login — erreurs", () => {
  it("affiche le message du back et ne redirige pas (mauvais mot de passe, 429...)", async () => {
    employeeLogin.mockResolvedValue({ success: false, code: "RATE_LIMITED", message: "Trop de tentatives." });
    const { onLogin } = renderLogin("employee");
    submit();
    expect(await screen.findByText("Trop de tentatives.")).toBeInTheDocument();
    expect(mockNavigate).not.toHaveBeenCalled();
    expect(onLogin).not.toHaveBeenCalled();
  });

  it.each([
    ["ACCOUNT_SUSPENDED", "Votre compte est suspendu. Contactez l'administration."],
    ["NO_ACTIVE_CONTRACT", "Vous n'avez aucun contrat en cours. Contactez l'administration."],
  ])("employé refusé (%s) : affiche le message du back, sans connexion", async (code, message) => {
    employeeLogin.mockResolvedValue({ success: false, status: 403, code, message });
    const { onLogin } = renderLogin("employee");
    submit();
    expect(await screen.findByText(message)).toBeInTheDocument();
    expect(onLogin).not.toHaveBeenCalled();
  });
});

describe("Login — session coupée par le back", () => {
  it("affiche le message gardé lors de la reconnexion refusée (suspension, contrat)", async () => {
    sessionStorage.setItem("sessionEndMessage", "Votre compte est suspendu. Contactez l'administration.");
    renderLogin("employee");
    expect(await screen.findByText("Votre compte est suspendu. Contactez l'administration.")).toBeInTheDocument();
    expect(sessionStorage.getItem("sessionEndMessage")).toBeNull();
  });

  it("sans message gardé, aucun toast", () => {
    sessionStorage.clear();
    renderLogin("employee");
    expect(screen.queryByText(/suspendu/)).not.toBeInTheDocument();
  });
});

describe("Login — comptes démo", () => {
  it("n'envoie qu'un rôle, sans identifiant", async () => {
    demoLoginS.mockResolvedValue({ success: true, userConnected: { userRole: "Director" } });
    renderLogin("employee");
    fireEvent.click(screen.getAllByText("Directeur")[0]);
    await waitFor(() => expect(mockNavigate).toHaveBeenCalledWith("/adminspace", { replace: true }));
    expect(demoLoginS).toHaveBeenCalledWith("director");
  });

  it("propose un seul compte démo côté étudiant", () => {
    renderLogin("student");
    expect(screen.getAllByText("Connexion démo →")).toHaveLength(1);
  });
});
