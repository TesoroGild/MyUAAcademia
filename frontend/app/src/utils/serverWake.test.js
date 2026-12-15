import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { startServerWake } from "./serverWake.util";

const UP = { success: true };
const DOWN = { success: false, status: 503, message: "La base de données ne répond pas." };
const NETWORK = { success: false, message: "Impossible de contacter le serveur" };

// check qui répond après `ms` millisecondes
const after = (ms, res) => () => new Promise((resolve) => setTimeout(() => resolve(res), ms));

let states;
const onState = (s, detail) => states.push(detail ? `${s}: ${detail}` : s);

beforeEach(() => {
  states = [];
  vi.useFakeTimers();
});
afterEach(() => vi.useRealTimers());

describe("startServerWake", () => {
  it("réponse rapide (AWS, serveur éveillé) : aucun bandeau", async () => {
    startServerWake({ check: after(500, UP), onState });
    await vi.advanceTimersByTimeAsync(10000);
    expect(states).toEqual(["checking", "up"]);
  });

  it("réveil lent : le bandeau apparaît à 3 s, puis disparaît au 200", async () => {
    startServerWake({ check: after(40000, UP), onState });
    await vi.advanceTimersByTimeAsync(2999);
    expect(states).toEqual(["checking"]);
    await vi.advanceTimersByTimeAsync(1);
    expect(states).toEqual(["checking", "waking"]);
    await vi.advanceTimersByTimeAsync(37000);
    expect(states).toEqual(["checking", "waking", "up"]);
  });

  it("503 puis 200 : réessaie toutes les 5 s", async () => {
    const check = vi.fn().mockResolvedValueOnce(DOWN).mockResolvedValueOnce(NETWORK).mockResolvedValue(UP);
    startServerWake({ check, onState });
    await vi.advanceTimersByTimeAsync(0);
    expect(states).toEqual(["checking", "waking"]);
    await vi.advanceTimersByTimeAsync(5000);
    expect(check).toHaveBeenCalledTimes(2);
    await vi.advanceTimersByTimeAsync(5000);
    expect(check).toHaveBeenCalledTimes(3);
    expect(states.at(-1)).toBe("up");
  });

  it("toujours en panne : abandonne vers 90 s avec le message du back", async () => {
    const check = vi.fn().mockResolvedValue(DOWN);
    startServerWake({ check, onState });
    await vi.advanceTimersByTimeAsync(84999);
    expect(states.at(-1)).toBe("waking");
    await vi.advanceTimersByTimeAsync(10000);
    expect(states.at(-1)).toBe("down: La base de données ne répond pas.");
    const calls = check.mock.calls.length;
    await vi.advanceTimersByTimeAsync(60000);
    expect(check).toHaveBeenCalledTimes(calls); // plus aucun essai
  });

  it("erreur réseau jusqu'au bout : pas de détail (texte par défaut du bandeau)", async () => {
    startServerWake({ check: vi.fn().mockResolvedValue(NETWORK), onState });
    await vi.advanceTimersByTimeAsync(95000);
    expect(states.at(-1)).toBe("down");
  });

  it("arrêt (page démontée) : plus aucun essai ni changement d'état", async () => {
    const check = vi.fn().mockResolvedValue(DOWN);
    const stop = startServerWake({ check, onState });
    await vi.advanceTimersByTimeAsync(0);
    stop();
    await vi.advanceTimersByTimeAsync(30000);
    expect(check).toHaveBeenCalledTimes(1);
    expect(states).toEqual(["checking", "waking"]);
  });
});
