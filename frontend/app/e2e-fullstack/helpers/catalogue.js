import { expect } from "@playwright/test";
import { getRegistrationSessions, sessionLabel } from "../../src/utils/sessions.util.js";

const ADMIN_CODE = "E2E-ADM-001";

/** Crée un programme avec le vrai admin (même corps que le formulaire du front) et renvoie son titre. */
export async function createProgram(admin, suffix) {
  const program = {
    title: `E2E-${suffix}`,
    programName: `Programme E2E ${suffix}`,
    descriptions: "Créé par un test de bout en bout.",
    grade: "Certificate",
    department: "Informatique",
    faculty: "Sciences",
    employeeCode: ADMIN_CODE,
  };
  const response = await admin.post("Program/program", { data: program });
  expect(response.status(), await response.text()).toBe(200);
  return program.title;
}

/** Première session ouverte à l'inscription aujourd'hui, calculée par le même code que la page d'inscription du front. */
export function openRegistrationSession(now = new Date()) {
  const [session] = getRegistrationSessions(now);
  if (!session)
    throw new Error("Aucune session ouverte à l'inscription : le calendrier du front doit en garantir une.");
  return { session: session.session, year: String(session.year), label: sessionLabel(session) };
}

/** Salle, cours et séance créés par le vrai admin, dans la session ouverte à l'inscription. Renvoie leurs identifiants. */
export async function createCourseSession(admin, programTitle, suffix, { price = 400, taughtBy } = {}) {
  const { session, year, label } = openRegistrationSession();
  const classeName = `SALLE-${suffix}`;
  const sigle = `E2E${suffix}`;

  const room = await admin.post("Classe/classes", {
    data: { classeName, capacity: 30, typeOfClasse: "Salle de cours", employeeCode: ADMIN_CODE },
  });
  expect(room.status(), await room.text()).toBe(200);

  const course = await admin.post("Course/courses", {
    data: {
      sigle,
      fullName: `Cours E2E ${suffix}`,
      price,
      credits: 3,
      summer: 1,
      autumn: 1,
      winter: 1,
      employeeCode: ADMIN_CODE,
      programTitle,
    },
  });
  expect(course.status(), await course.text()).toBe(200);

  const scheduled = await admin.post("ClasseCourse/classe-course", {
    data: {
      classeName,
      courseSigle: sigle,
      jours: "Lundi",
      startTime: "09:00",
      endTime: "12:00",
      sessionCourse: session,
      yearCourse: year,
      employeeCode: ADMIN_CODE,
      // Comme le formulaire du front : sans professeur, sauf si le scénario en demande un (taughtBy)
      ...(taughtBy ? { taughtBy } : {}),
    },
  });
  expect(scheduled.status(), await scheduled.text()).toBe(200);

  const { id: ccourseId } = await scheduled.json();
  return { sigle, classeName, session, year, label, price, ccourseId };
}
