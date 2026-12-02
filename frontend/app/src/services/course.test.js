import { describe, it, expect, vi, beforeEach } from "vitest";
import axios from "axios";
import { getAvailableCoursesS } from "./course.service";

vi.mock("axios");

const periods = { sessionCourse: "Hiver", yearCourse: "2027" };

beforeEach(() => vi.resetAllMocks());

describe("getAvailableCoursesS", () => {
  it("renvoie la liste telle que le back la donne", async () => {
    axios.post.mockResolvedValue({ data: [{ id: 1 }] });
    expect(await getAvailableCoursesS(periods, "ABCD12345678")).toEqual([{ id: 1 }]);
  });

  it("garde code, status et message d'une erreur du back", async () => {
    axios.post.mockRejectedValue({
      response: { status: 409, data: { code: "REGISTRATION_CLOSED", message: "Les inscriptions sont fermées." } },
    });
    expect(await getAvailableCoursesS(periods, "ABCD12345678")).toEqual({
      success: false,
      status: 409,
      code: "REGISTRATION_CLOSED",
      message: "Les inscriptions sont fermées.",
    });
  });

  it("renvoie un message clair si le serveur ne répond pas", async () => {
    axios.post.mockRejectedValue(new Error("Network Error"));
    const res = await getAvailableCoursesS(periods, "ABCD12345678");
    expect(res.success).toBe(false);
    expect(res.message).toBe("Impossible de contacter le serveur");
  });
});
