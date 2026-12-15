import { describe, it, expect, vi, beforeEach } from "vitest";
import axios from "axios";
import { getAvailableCoursesS, copySessionS } from "./course.service";
import { getProgramSessionCoursesS } from "./course.service";
import { getClassesCoursesByProgramS, getClassesCoursesS, getProfCourseS } from "./course.service";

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

describe("copySessionS", () => {
  const params = { fromSession: "Hiver", fromYear: "2026", toSession: "Hiver", toYear: "2027", keepProfessors: true };

  it("envoie les paramètres à la bonne route et renvoie le résumé du back", async () => {
    axios.post.mockResolvedValue({ data: { success: true, copied: 40, withoutProfessor: 2, skipped: [] } });
    const res = await copySessionS(params);
    expect(axios.post).toHaveBeenCalledWith(expect.stringMatching(/\/ClasseCourse\/copy-session$/), params, {
      withCredentials: true,
    });
    expect(res).toEqual({ success: true, copied: 40, withoutProfessor: 2, skipped: [] });
  });

  it("garde le code d'une erreur du back", async () => {
    axios.post.mockRejectedValue({
      response: { status: 409, data: { code: "TARGET_SESSION_CLOSED", message: "Session commencée." } },
    });
    expect(await copySessionS(params)).toMatchObject({ success: false, status: 409, code: "TARGET_SESSION_CLOSED" });
  });
});

describe("getProgramSessionCoursesS", () => {
  it("garde le code d'une erreur du back", async () => {
    axios.post.mockRejectedValue({
      response: { status: 400, data: { code: "UNKNOWN_SESSION", message: "Session inconnue." } },
    });
    expect(
      await getProgramSessionCoursesS({ programTitle: "INF", sessionCourse: "Hiver", yearCourse: "2027" }),
    ).toMatchObject({ success: false, status: 400, code: "UNKNOWN_SESSION" });
  });
});

describe("séances : routes protégées", () => {
  it("envoient le cookie de session", async () => {
    axios.get.mockResolvedValue({ data: [] });
    await getClassesCoursesS();
    expect(axios.get).toHaveBeenLastCalledWith(expect.stringMatching(/\/ClasseCourse\/classe-course$/), {
      withCredentials: true,
    });
    await getClassesCoursesByProgramS("INF-BAC");
    expect(axios.get).toHaveBeenLastCalledWith(expect.stringMatching(/\/ClasseCourse\/classe-course\/INF-BAC$/), {
      withCredentials: true,
    });
  });
});

describe("getProfCourseS", () => {
  it("renvoie les séances du prof", async () => {
    axios.get.mockResolvedValue({ data: [{ id: 1 }] });
    expect(await getProfCourseS("P1")).toEqual({ success: true, courses: [{ id: 1 }] });
  });

  it("200 qui n'est pas une liste (proxy, simulation incomplète) : un échec avec message, pas un plantage", async () => {
    axios.get.mockResolvedValue({ data: { message: "ok" } });
    expect(await getProfCourseS("P1")).toEqual({ success: false, message: "Réponse inattendue du serveur." });
    axios.get.mockResolvedValue({ data: "<!doctype html>" });
    expect((await getProfCourseS("P1")).success).toBe(false);
  });
});
