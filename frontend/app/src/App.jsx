import { useState, useEffect, useCallback, useRef } from "react";
import { Navigate, Route, Routes, useNavigate } from "react-router-dom";
import "./App.css";
import ProtectedRoute from "./components/ProtectedRoute.jsx";
import PageViewTracker from "./components/PageViewTracker.jsx";
import ServerWakeBanner from "./components/ServerWakeBanner.jsx";
import ApplyPrograms from "./pages/student/choice/apply.jsx";
import { createPageShowGuard, createStorageSync } from "./utils/sessionSync.util";
import { handleRejectedSessionCheck } from "./utils/sessionEnd.util";

// ── Public ────────────────────────────────────────────────────────────────────
import Home from "./pages/home/home.jsx";
import ProgramsByGrade from "./pages/program/progs-by-grade/progsbygrade.jsx";
import AdmissionForm from "./pages/admission/form.jsx";
import AdmissionBill from "./pages/admission/bill.jsx";
import PaymentAdmission from "./pages/admission/payment.jsx";
import AdmissionVerify from "./pages/admission/verify.jsx";
import Contact from "./pages/contact/contact";
import Notfound from "./pages/specials/notfound.jsx";
import ResetPassword from "./pages/change-pwd/resetpassword.jsx";
import Forbidden from "./pages/specials/forbidden.jsx";

// ── Auth ──────────────────────────────────────────────────────────────────────
import Login from "./pages/login/login";

// ── Student ───────────────────────────────────────────────────────────────────
import StudentSpace from "./pages/space/studentspace.jsx";
import Bill from "./pages/bill/bill";
import Bulletin from "./pages/bulletin/bulletin";
import StudentPlanning from "./pages/planning/studentplanning.jsx";
import PaymentCourse from "./pages/admission/paymentcourse.jsx";
import Progress from "./pages/progress/progress";
import Subscribe from "./pages/subscribe/subscribe";
import StudentDetails from "./pages/student/details/details.jsx";
import ProgramChoice from "./pages/student/choice/choice.jsx";

// ── Professor ─────────────────────────────────────────────────────────────────
import ProfessorSpace from "./pages/space/professorspace.jsx";
import AddStudentsNotes from "./pages/professor/add-students-notes/addnotes.jsx";
import ProfessorAcademicPlanning from "./pages/planning/professorplanning.jsx";
import ProfessorCourses from "./pages/professor/courses/courses.jsx";
import ProfessorRooms from "./pages/professor/rooms/rooms.jsx";

// ── Admin ─────────────────────────────────────────────────────────────────────
import AdminSpace from "./pages/space/adminspace.jsx";
import AdminPlanning from "./pages/planning/adminplanning.jsx";
import ProgramCreate from "./pages/employee/program/programcreate.jsx";
import Class from "./pages/program/class/class.jsx";
import Classroom from "./pages/program/classroom/classroom.jsx";
import CourseCreate from "./pages/employee/course/coursecreate.jsx";
import AssignProfessor from "./pages/employee/add/assignprofessor.jsx";
import EmployeeDetails from "./pages/employee/details/details.jsx";
import EmployeeCreate from "./pages/employee/create/employeecreate.jsx";
import EmployeesList from "./pages/employee/list/employeeslist.jsx";
import Inscription from "./pages/student/inscription/inscription.jsx";
import Course from "./pages/student/course/course.jsx";
import CourseEnrollment from "./pages/student/create/create.jsx";
import StudentList from "./pages/student/list/list.jsx";
import ContractCreate from "./pages/employee/contract/contract.jsx";
import AssignContract from "./pages/employee/contract/assign.jsx";

import { getUserBySessionS } from "./services/auth.service.js";

const readStoredUser = () => {
  try {
    return JSON.parse(localStorage.getItem("user"));
  } catch {
    return null;
  }
};

const App = () => {
  const [user, setUser] = useState(readStoredUser);
  const [demoBlocked, setDemoBlocked] = useState(false);
  const navigate = useNavigate();

  const saveUser = useCallback((u) => {
    setUser(u);
    localStorage.setItem("user", JSON.stringify(u));
    localStorage.setItem("userRole", u.userRole);
    localStorage.setItem("justLoggedIn", "true");
  }, []);

  const refreshUser = useCallback(async () => {
    const response = await getUserBySessionS();
    if (response.success) saveUser(response.userConnected);
    return response.success;
  }, [saveUser]);

  useEffect(() => {
    if (!localStorage.getItem("user")) return;
    const validate = async () => {
      try {
        const response = await getUserBySessionS();
        if (response.success) {
          // Le rôle vient de la réponse, pas du localStorage : il peut avoir changé (nouveau contrat)
          saveUser(response.userConnected);
        } else {
          // Suspension ou fin de contrat : déconnexion avec message ; sinon, simple session expirée
          const loginPath = handleRejectedSessionCheck(response);
          setUser(null);
          if (loginPath) navigate(loginPath, { replace: true });
        }
      } catch (error) {
        console.error(error);
      }
    };
    validate();
  }, [saveUser, navigate]);

  useEffect(() => {
    const show = () => {
      setDemoBlocked(true);
      setTimeout(() => setDemoBlocked(false), 5000);
    };
    window.addEventListener("demo-blocked", show);
    return () => window.removeEventListener("demo-blocked", show);
  }, []);

  useEffect(() => {
    const onStorage = createStorageSync({ onLogout: () => setUser(null), onLogin: setUser });
    window.addEventListener("storage", onStorage);
    return () => window.removeEventListener("storage", onStorage);
  }, []);

  // Utilisateur affiché par la page, lu au moment où le navigateur la ressort de son cache
  const shownUser = useRef(user);
  useEffect(() => {
    shownUser.current = user;
  }, [user]);

  useEffect(() => {
    const onPageShow = createPageShowGuard({
      getShownUser: () => shownUser.current,
      reload: () => window.location.reload(),
    });
    window.addEventListener("pageshow", onPageShow);
    return () => window.removeEventListener("pageshow", onPageShow);
  }, []);

  return (
    <div>
      {/* Appelle /api/health au chargement : réveille l'hébergement gratuit et le dit si c'est long */}
      <ServerWakeBanner />

      {demoBlocked && (
        <div className="fixed top-4 left-1/2 -translate-x-1/2 z-50 bg-amber-50 border border-amber-300 text-amber-800 rounded-xl px-5 py-3 text-sm shadow-md">
          Compte de démonstration : cette action est désactivée.
        </div>
      )}

      <PageViewTracker />

      <Routes>
        {/* ── Public ── */}
        <Route path="/" element={<Navigate replace to="/home" />} />
        <Route path="/home" element={<Home />} />
        <Route path="/programs/:grade" element={<ProgramsByGrade />} />
        <Route path="/admission" element={<AdmissionForm />} />
        <Route path="/admission/bill" element={<AdmissionBill />} />
        <Route path="/admission/payment" element={<PaymentAdmission />} />
        <Route path="/admission/verify" element={<AdmissionVerify />} />
        <Route path="/contact" element={<Contact />} />
        <Route path="/login/user" element={<Login type="student" onLogin={saveUser} />} />
        <Route path="/login/employee" element={<Login type="employee" onLogin={saveUser} />} />
        <Route path="/forbidden" element={<Forbidden />} />

        {/* ── Users ── */}
        <Route path="/resetpwd" element={<ResetPassword user={user} />} />

        {/* ── Student ── */}
        <Route element={<ProtectedRoute allowedRoles={["student"]} redirectPath="/login/user" />}>
          <Route path="/studentspace" element={<StudentSpace user={user} />} />
          <Route path="/bill/courses" element={<Bill user={user} />} />
          <Route path="/bulletin" element={<Bulletin user={user} />} />
          <Route path="/StudentPlanning" element={<StudentPlanning user={user} />} />
          <Route path="/payment/courses" element={<PaymentCourse user={user} />} />
          <Route path="/progress" element={<Progress user={user} />} />
          <Route path="/subscribe" element={<Subscribe user={user} />} />
          <Route path="/applications" element={<ProgramChoice user={user} refreshUser={refreshUser} />} />
          <Route path="/applications/apply" element={<ApplyPrograms user={user} refreshUser={refreshUser} />} />
          <Route path="/student/:permanentcode" element={<StudentDetails user={user} />} />
        </Route>

        {/* ── Employees ── */}
        <Route
          element={<ProtectedRoute allowedRoles={["admin", "director", "professor"]} redirectPath="/login/employee" />}
        >
          <Route path="/employee/:usercode" element={<EmployeeDetails user={user} />} />
        </Route>

        {/* ── Professor ── */}
        <Route element={<ProtectedRoute allowedRoles={["professor"]} redirectPath="/login/employee" />}>
          <Route path="/professorspace" element={<ProfessorSpace user={user} />} />
          <Route path="/professor/grades" element={<AddStudentsNotes user={user} />} />
          <Route path="/professorplanning" element={<ProfessorAcademicPlanning user={user} />} />
          <Route path="/professor/courses" element={<ProfessorCourses user={user} />} />
          <Route path="/professor/rooms" element={<ProfessorRooms user={user} />} />
        </Route>

        {/* ── Admin ── */}
        <Route element={<ProtectedRoute allowedRoles={["admin", "director"]} redirectPath="/login/employee" />}>
          <Route path="/adminspace" element={<AdminSpace user={user} />} />
          <Route path="/adminplanning" element={<AdminPlanning user={user} />} />
          <Route path="/employee/program/program" element={<ProgramCreate user={user} />} />
          <Route path="/employee/program/class" element={<Class user={user} />} />
          <Route path="/employee/program/classroom" element={<Classroom user={user} />} />
          <Route path="/employee/program/course" element={<CourseCreate user={user} />} />
          <Route path="/employee/employee/assign-course" element={<AssignProfessor user={user} />} />
          <Route path="/employee/employee/create" element={<EmployeeCreate user={user} />} />
          <Route path="/employee/employee/list" element={<EmployeesList user={user} />} />
          <Route path="/employee/student/list" element={<StudentList user={user} />} />
          <Route path="/employee/student/create" element={<CourseEnrollment user={user} />} />
          <Route path="/employee/student/course" element={<Course user={user} />} />
          <Route path="/employee/student/inscription" element={<Inscription user={user} />} />
          <Route path="/employee/contracts" element={<ContractCreate user={user} />} />
          <Route path="/employee/contracts/assign" element={<AssignContract user={user} />} />
          <Route path="/admin/student/:permanentcode" element={<StudentDetails user={user} />} />
        </Route>

        {/* ── Fallback ── */}
        <Route path="/notfound" element={<Notfound />} />
        <Route path="*" element={<Navigate replace to="/notfound" />} />
      </Routes>
    </div>
  );
};

export default App;
