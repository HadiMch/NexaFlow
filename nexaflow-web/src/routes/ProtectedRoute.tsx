import { Navigate, Outlet, useLocation } from "react-router";
import { useAuth } from "../context/AuthContext";
import { NoWorkspace, PageLoader, SessionError } from "./RouteStates";

export default function ProtectedRoute() {
  const { status, user } = useAuth();
  const location = useLocation();

  if (status === "loading") {
    return <PageLoader />;
  }

  if (status === "error") {
    return <SessionError />;
  }

  if (status !== "authenticated") {
    return (
      <Navigate
        to="/login"
        replace
        state={{from: location.pathname + location.search,}}
      />
    );
  }

  if (!user || user.workspaces.length === 0) {
    return <NoWorkspace />;
  }

  return <Outlet />;
}