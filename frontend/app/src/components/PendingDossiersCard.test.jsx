import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import PendingDossiersCard from "./PendingDossiersCard";

const renderCard = (count) =>
  render(
    <MemoryRouter>
      <PendingDossiersCard studentsCount={count} />
    </MemoryRouter>,
  );

describe("Carte « dossiers à traiter »", () => {
  it("ne compte que les candidatures étudiantes (plus de dossiers employés)", () => {
    renderCard(3);
    expect(screen.getByText("3 dossiers à traiter")).toBeInTheDocument();
    expect(screen.getByText("Candidatures étudiantes")).toBeInTheDocument();
    expect(screen.queryByText("Dossiers employés")).not.toBeInTheDocument();
  });

  it("affiche « Tout est à jour » à 0", () => {
    renderCard(0);
    expect(screen.getByText("Tout est à jour")).toBeInTheDocument();
  });
});
