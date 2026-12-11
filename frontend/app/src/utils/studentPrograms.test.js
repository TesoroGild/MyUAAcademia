import { currentPrograms, facultyOptions, departmentOptions, matchesOrg } from "./studentPrograms.util";

const INF = {
  title: "BAC-INF",
  faculty: "Sciences",
  department: "Informatique",
  status: "Enrolled",
  hasFinished: false,
};
const MATH = {
  title: "CERT-MAT",
  faculty: "Sciences",
  department: "Mathématiques",
  status: "Pending",
  hasFinished: false,
};
const DRT = { title: "BAC-DRT", faculty: "Droit", department: "Droit civil", status: "Enrolled", hasFinished: true };

const WEI = { permanentCode: "W", programs: [INF, MATH] };
const ANA = { permanentCode: "A", programs: [DRT] };
const NONE = { permanentCode: "N", programs: [] };
const OLD = { permanentCode: "O", programs: null }; // routes où le back ne charge pas les programmes

describe("currentPrograms", () => {
  it("garde les inscriptions en cours, pas les candidatures ni les diplômes", () => {
    expect(currentPrograms([INF, MATH, DRT])).toEqual([INF]);
  });

  it("accepte une liste absente", () => {
    expect(currentPrograms(null)).toEqual([]);
  });
});

describe("options des filtres", () => {
  it("liste les facultés de tous les programmes liés, sans doublon, triées", () => {
    expect(facultyOptions([WEI, ANA, NONE, OLD])).toEqual(["Droit", "Sciences"]);
  });

  it("limite les départements à la faculté choisie", () => {
    expect(departmentOptions([WEI, ANA], "Sciences")).toEqual(["Informatique", "Mathématiques"]);
    expect(departmentOptions([WEI, ANA], "")).toEqual(["Droit civil", "Informatique", "Mathématiques"]);
  });
});

describe("matchesOrg", () => {
  it("laisse tout passer sans filtre, même un étudiant sans programme", () => {
    expect(matchesOrg(NONE, { faculty: "", department: "" })).toBe(true);
  });

  it("retient un étudiant si au moins un programme correspond, candidature comprise", () => {
    expect(matchesOrg(WEI, { faculty: "Sciences", department: "Mathématiques" })).toBe(true);
    expect(matchesOrg(WEI, { faculty: "Droit", department: "" })).toBe(false);
  });

  it("exige faculté et département sur le même programme", () => {
    expect(matchesOrg(WEI, { faculty: "Droit", department: "Informatique" })).toBe(false);
  });

  it("écarte un étudiant sans programmes chargés dès qu'un filtre est actif", () => {
    expect(matchesOrg(OLD, { faculty: "Sciences", department: "" })).toBe(false);
  });
});
