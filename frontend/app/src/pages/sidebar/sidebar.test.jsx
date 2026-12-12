import { render, screen, fireEvent } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { vi } from "vitest";
import Sidebar from "./sidebar";

vi.mock("../../services/auth.service", () => ({ logoutS: vi.fn() }));

const STUDENT = { userRole: "Student", firstName: "Wei", lastName: "Chen", permanentCode: "CHEW7758200122" };

const renderSidebar = () =>
  render(
    <MemoryRouter initialEntries={["/studentspace"]}>
      <Sidebar user={STUDENT} />
      <Routes>
        <Route path="/studentspace" element={<p>Tableau</p>} />
        <Route path="/applications" element={<p>Page candidatures</p>} />
      </Routes>
    </MemoryRouter>,
  );

const menuButton = () => screen.getByRole("button", { name: /menu/i });
const drawer = () => document.getElementById("app-sidebar");

describe("Sidebar — tiroir mobile", () => {
  it("est fermée au départ, avec un bouton pour l'ouvrir", () => {
    renderSidebar();
    expect(menuButton()).toHaveAccessibleName("Ouvrir le menu");
    expect(menuButton()).toHaveAttribute("aria-expanded", "false");
    expect(drawer()).toHaveClass("-translate-x-full");
    expect(screen.queryByTestId("sidebar-overlay")).not.toBeInTheDocument();
  });

  it("s'ouvre et se ferme avec le bouton rond", () => {
    renderSidebar();
    fireEvent.click(menuButton());
    expect(menuButton()).toHaveAccessibleName("Fermer le menu");
    expect(menuButton()).toHaveAttribute("aria-expanded", "true");
    expect(drawer()).not.toHaveClass("-translate-x-full");
    fireEvent.click(menuButton());
    expect(drawer()).toHaveClass("-translate-x-full");
  });

  it("se ferme en touchant le fond grisé ou avec Échap", () => {
    renderSidebar();
    fireEvent.click(menuButton());
    fireEvent.click(screen.getByTestId("sidebar-overlay"));
    expect(drawer()).toHaveClass("-translate-x-full");

    fireEvent.click(menuButton());
    fireEvent.keyDown(document, { key: "Escape" });
    expect(drawer()).toHaveClass("-translate-x-full");
  });

  it("se ferme après une navigation", () => {
    renderSidebar();
    fireEvent.click(menuButton());
    fireEvent.click(screen.getByText("Candidatures"));
    expect(screen.getByText("Page candidatures")).toBeInTheDocument();
    expect(drawer()).toHaveClass("-translate-x-full");
  });

  it("reste visible sur grand écran (classes lg)", () => {
    renderSidebar();
    expect(drawer()).toHaveClass("lg:static", "lg:translate-x-0");
    expect(menuButton()).toHaveClass("lg:hidden");
  });
});
