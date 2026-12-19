import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import PhoneField from "./PhoneField";

describe("PhoneField", () => {
  it("vide : commence par l'indicatif du Canada, en format international", () => {
    render(<PhoneField onChange={vi.fn()} />);
    expect(screen.getByRole("textbox")).toHaveValue("+1");
  });

  it("affiche un numéro étranger avec son indicatif, pas au format nord-américain", () => {
    render(<PhoneField value="+33612345678" onChange={vi.fn()} />);
    expect(screen.getByRole("textbox")).toHaveValue("+33 6 12 34 56 78");
  });

  it("drapeaux intégrés : aucune image chargée depuis un site externe", () => {
    const { container } = render(<PhoneField value="+15145550123" onChange={vi.fn()} />);
    expect(container.querySelector("img")).toBeNull();
    expect(container.querySelector(".PhoneInputCountryIcon svg")).not.toBeNull();
  });
});
