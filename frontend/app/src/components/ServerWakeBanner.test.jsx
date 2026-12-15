import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import ServerWakeBanner from "./ServerWakeBanner";
import { checkHealthS } from "../services/health.service";

vi.mock("../services/health.service", () => ({ checkHealthS: vi.fn() }));

const advance = (ms) => act(() => vi.advanceTimersByTimeAsync(ms));

beforeEach(() => {
  vi.clearAllMocks();
  vi.useFakeTimers();
});
afterEach(() => vi.useRealTimers());

describe("ServerWakeBanner", () => {
  it("serveur éveillé : rien ne s'affiche", async () => {
    checkHealthS.mockResolvedValue({ success: true });
    render(<ServerWakeBanner />);
    await advance(5000);
    expect(screen.queryByRole("status")).not.toBeInTheDocument();
    expect(checkHealthS).toHaveBeenCalledTimes(1);
  });

  it("réveil : le message apparaît après 3 s et disparaît au 200", async () => {
    checkHealthS.mockResolvedValueOnce({ success: false, status: 503, message: "Base indisponible." });
    checkHealthS.mockResolvedValue({ success: true });
    render(<ServerWakeBanner />);
    await advance(3000);
    expect(screen.getByRole("status")).toHaveTextContent("Réveil du serveur (hébergement gratuit)");
    await advance(5000);
    expect(screen.queryByRole("status")).not.toBeInTheDocument();
  });

  it("panne : message d'erreur, puis « Réessayer » relance les essais", async () => {
    checkHealthS.mockResolvedValue({ success: false, status: 503, message: "Base indisponible." });
    render(<ServerWakeBanner />);
    await advance(95000);
    expect(screen.getByRole("alert")).toHaveTextContent("Le serveur ne répond pas. Réessayez dans quelques minutes.");
    expect(screen.getByRole("alert")).toHaveTextContent("Base indisponible.");

    checkHealthS.mockResolvedValue({ success: true });
    fireEvent.click(screen.getByText("Réessayer"));
    await advance(0);
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });
});
