import { Navigate, Outlet, useLocation } from "react-router";

import { useAuth } from "../context/AuthContext";
import useSessionGeneration from "../hooks/useSessionGeneration";
import { getWorkspaceRevision } from "../services/workspaceSelection";

import { NoWorkspace, PageLoader, SessionError } from "./RouteStates";

export default function ProtectedRoute() {
  const { status, user } = useAuth();
  const location = useLocation();
  const sessionGeneration = useSessionGeneration();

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
        state={{
          from: location.pathname + location.search,
        }}
      />
    );
  }

  const workspaceIndependentRoute =
    location.pathname === "/workspaces" || location.pathname === "/account";

  if ((!user || user.workspaces.length === 0) && !workspaceIndependentRoute) {
    return <NoWorkspace />;
  }

  // Reset protected UI state when the account, authentication
  // session, or selected workspace changes.
  return <Outlet key={`${user?.id}:${sessionGeneration}:${getWorkspaceRevision()}`} />;
}
