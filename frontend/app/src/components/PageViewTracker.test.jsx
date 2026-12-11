import { vi } from "vitest";
import { render, fireEvent, screen } from "@testing-library/react";
import { MemoryRouter, Link, Route, Routes } from "react-router-dom";
import PageViewTracker from "./PageViewTracker";
import { resetAnalyticsQueue } from "../utils/analytics.util";

const renderApp = (code) =>
  render(
    <MemoryRouter initialEntries={["/"]}>
      <PageViewTracker code={code} />
      <Routes>
        <Route path="/" element={<Link to="/admin/student/CHEW7758200122">Dossier</Link>} />
        <Route path="/admin/student/:code" element={<p>Dossier ouvert</p>} />
      </Routes>
    </MemoryRouter>,
  );

beforeEach(() => {
  document.head.innerHTML = "";
  resetAnalyticsQueue();
  window.goatcounter = { count: vi.fn() };
});

afterEach(() => {
  delete window.goatcounter;
});

describe("PageViewTracker", () => {
  it("compte chaque changement de page, avec le chemin anonymisé", () => {
    renderApp("myua-demo");
    fireEvent.click(screen.getByText("Dossier"));
    expect(screen.getByText("Dossier ouvert")).toBeInTheDocument();
    expect(window.goatcounter.count.mock.calls.map(([arg]) => arg.path)).toEqual(["/", "/admin/student/:id"]);
  });

  it("ne charge ni ne compte rien sans code de site", () => {
    renderApp(null);
    fireEvent.click(screen.getByText("Dossier"));
    expect(window.goatcounter.count).not.toHaveBeenCalled();
    expect(document.querySelector("script[data-goatcounter]")).toBeNull();
  });
});
