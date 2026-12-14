import { render, screen, fireEvent } from "@testing-library/react";
import { vi } from "vitest";
import FloatingAlert, { AlertCard, FloatingAlertStack } from "./FloatingAlert";

describe("FloatingAlert", () => {
  it("reste visible quel que soit le défilement : position fixe, en haut", () => {
    render(<FloatingAlert type="success" message="Employé créé avec succès." />);
    const zone = screen.getByRole("status").parentElement;
    expect(zone).toHaveClass("fixed", "top-20");
  });

  it("annonce une erreur aux lecteurs d'écran (role alert), le reste en role status", () => {
    const { rerender } = render(<FloatingAlert type="error" message="Refusé" />);
    expect(screen.getByRole("alert")).toHaveTextContent("Refusé");

    rerender(<FloatingAlert type="warning" message="Attention" />);
    expect(screen.getByRole("status")).toHaveTextContent("Attention");
  });

  it("se ferme avec le bouton ×", () => {
    const onClose = vi.fn();
    render(<FloatingAlert type="error" message="Refusé" onClose={onClose} />);
    fireEvent.click(screen.getByRole("button", { name: "Fermer le message" }));
    expect(onClose).toHaveBeenCalledTimes(1);
  });

  it("sans onClose, pas de bouton ×", () => {
    render(<FloatingAlert type="success" message="OK" />);
    expect(screen.queryByRole("button", { name: "Fermer le message" })).not.toBeInTheDocument();
  });

  it("l'action ne soumet pas le formulaire qui contient le message", () => {
    const fn = vi.fn();
    const onSubmit = vi.fn((e) => e.preventDefault());
    render(
      <form onSubmit={onSubmit}>
        <FloatingAlert type="success" message="Créé." action={{ label: "Voir le dossier", fn }} />
      </form>,
    );
    fireEvent.click(screen.getByRole("button", { name: "Voir le dossier" }));
    expect(fn).toHaveBeenCalledTimes(1);
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it("empile plusieurs messages dans une seule zone", () => {
    render(
      <FloatingAlertStack>
        <AlertCard type="error" message="Premier" />
        <AlertCard type="warning" message="Second" />
      </FloatingAlertStack>,
    );
    expect(screen.getByRole("alert").parentElement).toBe(screen.getByRole("status").parentElement);
  });
});
