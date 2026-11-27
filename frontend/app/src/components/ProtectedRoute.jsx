import { Navigate, Outlet, useLocation } from "react-router-dom";

const ProtectedRoute = ({
  allowedRoles,
  redirectPath = '/',
  children,
}) => {
    const location = useLocation();

    let user = null;
    try {
        user = JSON.parse(localStorage.getItem("user"));
    } catch {
        user = null;
    }

    if (!user) {
        return <Navigate to={redirectPath} state={{ from: location }} replace/>;
    }

    const role = user.userRole?.toLowerCase();

    if (!allowedRoles.includes(role)) {
        return <Navigate to="/forbidden" replace />;
    }

    // Étudiant dont la phase n'est pas "active" : seules les pages /applications sont accessibles
    if (role === "student" && user.phase && user.phase !== "active" && !location.pathname.startsWith("/applications")) {
        return <Navigate to="/applications" replace />;
    }

    return children ? children : <Outlet />;
};

export default ProtectedRoute;