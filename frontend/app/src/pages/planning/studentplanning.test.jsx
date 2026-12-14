import { act, render, screen, waitFor } from "@testing-library/react";
import { vi } from "vitest";
import { getStudentSessionCoursesS } from "../../services/course.service";

vi.mock("../sidebar/sidebar", () => ({ default: () => null }));
vi.mock("../../services/course.service", () => ({ getStudentSessionCoursesS: vi.fn() }));

const user = { permanentCode: "ABCD12345678" };

// La page lit la date au chargement du module : on fixe la date AVANT de l'importer
const renderAt = async (date) => {
  vi.resetModules();
  vi.setSystemTime(date);
  const { default: StudentPlanning } = await import("./studentplanning");
  render(<StudentPlanning user={user} />);
  // Attend le chargement des cours lancé au montage, sinon il se termine après le test (« not wrapped in act »)
  await act(async () => {});
};

beforeAll(() => vi.useFakeTimers({ toFake: ["Date"] }));
afterAll(() => vi.useRealTimers());
beforeEach(() => {
  vi.clearAllMocks();
  getStudentSessionCoursesS.mockResolvedValue({ success: true, courses: [] });
});

describe("Calendrier étudiant — session affichée", () => {
  it("pendant une session, charge cette session avec son année", async () => {
    await renderAt(new Date(2026, 2, 10));
    expect(await screen.findByText(/^Hiver 2026 ·/)).toBeInTheDocument();
    await waitFor(() =>
      expect(getStudentSessionCoursesS).toHaveBeenCalledWith({
        permanentCode: "ABCD12345678",
        yearCourse: "2026",
        sessionCourse: "Hiver",
      }),
    );
  });

  it("pendant les vacances de Noël, montre la prochaine session (l'année suivante)", async () => {
    await renderAt(new Date(2026, 11, 25));
    expect(await screen.findByText(/Prochaine session : Hiver 2027/)).toBeInTheDocument();
    await waitFor(() =>
      expect(getStudentSessionCoursesS).toHaveBeenCalledWith(
        expect.objectContaining({ yearCourse: "2027", sessionCourse: "Hiver" }),
      ),
    );
  });

  it("ne recharge pas en boucle", async () => {
    await renderAt(new Date(2026, 2, 10));
    await screen.findByText(/^Hiver 2026 ·/);
    await new Promise((r) => setTimeout(r, 50));
    expect(getStudentSessionCoursesS).toHaveBeenCalledTimes(1);
  });
});
