import { Navigate, Outlet, useLocation } from "react-router";

import { useAuth } from "../context/AuthContext";
import { getWorkspaceRevision } from "../services/workspaceSelection";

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

  // Recreate the protected application whenever the selected
  // workspace changes. This clears workspace-specific UI state
  // such as forms, dialogs, and previously rendered records.
  return <Outlet key={getWorkspaceRevision()} />;
}
