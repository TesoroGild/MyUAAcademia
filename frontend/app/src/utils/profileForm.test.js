import { describe, it, expect } from "vitest";
import { buildProfilePayload } from "./profileForm.util";

const SECTIONS = [
  {
    title: "A",
    fields: [
      { id: "phoneNumber", type: "phone" },
      { id: "nas", type: "nas" },
    ],
  },
  { title: "B", fields: [{ id: "lastName" }] },
];

describe("buildProfilePayload", () => {
  it("n'envoie que les champs affichés, et convertit le NAS en nombre", () => {
    expect(
      buildProfilePayload(SECTIONS, { phoneNumber: "+1514", nas: "123456789", lastName: "Chen", pwd: "x" }),
    ).toEqual({ phoneNumber: "+1514", nas: 123456789, lastName: "Chen" });
  });

  it("un champ vide est absent du JSON (inchangé côté back)", () => {
    expect(JSON.stringify(buildProfilePayload(SECTIONS, { phoneNumber: "", nas: "", lastName: "Chen" }))).toBe(
      '{"lastName":"Chen"}',
    );
  });
});
