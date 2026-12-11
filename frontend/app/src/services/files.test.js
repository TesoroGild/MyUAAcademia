// @vitest-environment node
import { describe, it, expect, vi, beforeEach } from "vitest";
import axios from "axios";
import { getFilesS, viewStudentFileS } from "./files.service";

vi.mock("axios", () => ({ default: { get: vi.fn() } }));

// En mode blob, axios renvoie aussi le corps d'erreur sous forme de Blob
const blobError = (status, content, type = "application/json") => ({
  response: { status, data: new Blob([content], { type }) },
});

beforeEach(() => vi.clearAllMocks());

describe("viewStudentFileS — aperçu d'un document", () => {
  it("demande le fichier en blob, avec le cookie, et encode le nom", async () => {
    const pdf = new Blob(["%PDF"], { type: "application/pdf" });
    axios.get.mockResolvedValue({ data: pdf });

    const res = await viewStudentFileS("ABCD12345678", "relevé 2024.pdf");

    expect(res).toEqual({ success: true, file: pdf });
    const [url, options] = axios.get.mock.calls[0];
    expect(url).toMatch(/\/User\/files\/ABCD12345678\/relev%C3%A9%202024\.pdf\/view$/);
    expect(options).toEqual({ responseType: "blob", withCredentials: true });
  });

  it.each([
    [404, { message: "Document introuvable." }, "Document introuvable.", undefined],
    [403, { code: "NOT_OWNER", message: "Accès refusé." }, "Accès refusé.", "NOT_OWNER"],
    [415, { message: "Type de fichier non pris en charge." }, "Type de fichier non pris en charge.", undefined],
  ])("relit le message JSON caché dans le blob d'erreur (%i)", async (status, body, message, code) => {
    axios.get.mockRejectedValue(blobError(status, JSON.stringify(body)));
    expect(await viewStudentFileS("X", "a.pdf")).toEqual({ success: false, status, code, message });
  });

  it("garde le message par défaut si le JSON n'a pas de message", async () => {
    axios.get.mockRejectedValue(blobError(500, JSON.stringify({})));
    expect((await viewStudentFileS("X", "a.pdf")).message).toBe("Impossible d'afficher ce document.");
  });

  it("retombe sur fail() si le blob d'erreur n'est pas du JSON", async () => {
    axios.get.mockRejectedValue(blobError(502, "<html>Bad Gateway</html>", "text/html"));
    const res = await viewStudentFileS("X", "a.pdf");
    expect(res.success).toBe(false);
    expect(res.status).toBe(502);
    expect(res.message).toBe("Impossible d'afficher ce document.");
  });

  it("signale un serveur injoignable", async () => {
    axios.get.mockRejectedValue(new Error("Network Error"));
    expect(await viewStudentFileS("X", "a.pdf")).toEqual({
      success: false,
      message: "Impossible de contacter le serveur",
    });
  });
});

describe("getFilesS — liste des documents", () => {
  it("renvoie la liste en cas de succès", async () => {
    axios.get.mockResolvedValue({ data: [{ fileName: "photo.png" }] });
    expect(await getFilesS("X")).toEqual({ success: true, files: [{ fileName: "photo.png" }] });
  });

  it("renvoie success: false avec le message du back en cas d'échec", async () => {
    axios.get.mockRejectedValue({ response: { status: 403, data: { code: "NOT_OWNER", message: "Accès refusé." } } });
    expect(await getFilesS("X")).toMatchObject({ success: false, code: "NOT_OWNER", message: "Accès refusé." });
  });
});
