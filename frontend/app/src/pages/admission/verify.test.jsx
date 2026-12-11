import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { vi } from "vitest";
import AdmissionVerify from "./verify";
import { admissionS } from "../../services/user.service";

vi.mock("../../services/user.service", () => ({ admissionS: vi.fn() }));

const mockNavigate = vi.fn();
vi.mock("react-router-dom", async () => {
  const actual = await vi.importActual("react-router-dom");
  return { ...actual, useNavigate: () => mockNavigate };
});

const baseStudent = {
  firstname: "Marie",
  lastname: "Dupont",
  birthDay: "1995-06-15",
  sexe: "F",
  nationality: "Canadienne",
  personalEmail: "marie@test.com",
  phoneNumber: "+15145550123",
  streetAddress: "1 rue Test",
  nas: "",
  pwd: "Secure123!",
  schoolTranscript: [new File(["x"], "releve.pdf", { type: "application/pdf" })],
};

const renderVerify = (programTitle) =>
  render(
    <MemoryRouter
      initialEntries={[
        { pathname: "/admission/verify", state: { studentToRegister: { ...baseStudent, programTitle } } },
      ]}
    >
      <AdmissionVerify />
    </MemoryRouter>,
  );

const registered = {
  firstName: "Marie",
  lastName: "Dupont",
  personalEmail: "marie@test.com",
  permanentCode: "DUPM15069501",
};

beforeEach(() => vi.clearAllMocks());

describe("Vérification d'admission — contrat avec le back", () => {
  it("envoie les champs attendus par le back (password, programTitle répété, fichiers)", async () => {
    admissionS.mockResolvedValue({ success: true, studentRegistered: registered });
    renderVerify([
      { value: "INF", label: "INF" },
      { value: "MAT", label: "MAT" },
    ]);
    fireEvent.click(screen.getByText("Confirmer et passer au paiement"));

    await waitFor(() => expect(admissionS).toHaveBeenCalled());
    const fd = admissionS.mock.calls[0][0];
    expect(fd.get("password")).toBe("Secure123!");
    expect(fd.has("pwd")).toBe(false);
    expect(fd.getAll("programTitle")).toEqual(["INF", "MAT"]);
    expect(fd.has("userRole")).toBe(false);
    expect(fd.get("phoneNumber")).toBe("+15145550123");
    expect(fd.get("schoolTranscript").name).toBe("releve.pdf");
    expect(fd.has("nas")).toBe(false); // NAS vide : non envoyé
  });

  it("avec des programmes : passe au paiement avec le code permanent", async () => {
    admissionS.mockResolvedValue({ success: true, studentRegistered: registered });
    renderVerify([{ value: "INF", label: "INF" }]);
    expect(screen.getByText("Frais de dossier : 120 $ (1 × 120 $)")).toBeInTheDocument();
    fireEvent.click(screen.getByText("Confirmer et passer au paiement"));

    await waitFor(() => expect(mockNavigate).toHaveBeenCalled());
    const [path, { state }] = mockNavigate.mock.calls[0];
    expect(path).toBe("/admission/payment");
    expect(state.userInProcess).toMatchObject({ permanentCode: "DUPM15069501", titles: ["INF"] });
  });

  it("sans programme : 0 $, création du compte et saut direct à la confirmation", async () => {
    admissionS.mockResolvedValue({ success: true, studentRegistered: registered });
    renderVerify([]);
    expect(screen.getByText("Frais de dossier : 0 $")).toBeInTheDocument();
    fireEvent.click(screen.getByText("Créer mon compte"));

    await waitFor(() => expect(mockNavigate).toHaveBeenCalled());
    expect(mockNavigate.mock.calls[0][0]).toBe("/admission/bill");
    expect(admissionS.mock.calls[0][0].getAll("programTitle")).toEqual([]);
  });

  it("affiche le message du back si la création échoue (étudiant déjà existant)", async () => {
    admissionS.mockResolvedValue({ success: false, message: "L'étudiant existe déjà." });
    renderVerify([]);
    fireEvent.click(screen.getByText("Créer mon compte"));
    expect(await screen.findByText("L'étudiant existe déjà.")).toBeInTheDocument();
    expect(mockNavigate).not.toHaveBeenCalled();
  });
});
