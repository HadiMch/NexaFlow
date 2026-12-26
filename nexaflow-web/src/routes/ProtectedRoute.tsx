import { useEffect, useRef } from "react";
import { getPreviousAccountSession, hasAccountAdditionReachedLogin } from "../services/accountAdditionSession";

import { Navigate, Outlet, useLocation, useNavigationType } from "react-router";

import { useAuth } from "../context/AuthContext";
import useSessionGeneration from "../hooks/useSessionGeneration";
import { getWorkspaceRevision } from "../services/workspaceSelection";

import { NoWorkspace, PageLoader, SessionError } from "./RouteStates";

export default function ProtectedRoute() {
  const { status, user, cancelAddAccount, mfaPending } = useAuth();
  const location = useLocation();
  const navigationType = useNavigationType();
  const sessionGeneration = useSessionGeneration();

  const restoring = useRef(false);

  const shouldRestore =
    navigationType === "POP" &&
    hasAccountAdditionReachedLogin() &&
    status === "anonymous" &&
    !mfaPending &&
    Boolean(cancelAddAccount) &&
    getPreviousAccountSession() !== null;

  useEffect(() => {
    if (!shouldRestore || restoring.current || !cancelAddAccount) {
      return;
    }

    restoring.current = true;

    void cancelAddAccount()
      .catch(() => {
        // Rejected sessions remain unauthenticated.
      })
      .finally(() => {
        restoring.current = false;
      });
  }, [shouldRestore, cancelAddAccount]);

  if (shouldRestore) {
    return <PageLoader />;
  }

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
    location.pathname === "/workspaces" ||
    location.pathname === "/account" ||
    location.pathname === "/security";

  if ((!user || user.workspaces.length === 0) && !workspaceIndependentRoute) {
    return <NoWorkspace />;
  }

  // Account and workspace-management routes remain mounted across workspace changes.
  // Workspace-dependent pages reset when their selected workspace changes.
  const workspaceScopeKey = workspaceIndependentRoute
    ? "workspace-independent"
    : getWorkspaceRevision();

  return <Outlet key={`${user?.id}:${sessionGeneration}:${workspaceScopeKey}`} />;
}
