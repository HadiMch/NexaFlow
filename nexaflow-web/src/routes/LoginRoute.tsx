import { markAccountAdditionLoginReached } from "../services/accountAdditionSession";
import { lazy, Suspense, useLayoutEffect } from "react";
import { Navigate, useLocation } from "react-router";
import { useAuth } from "../context/AuthContext";
import { PageLoader } from "./RouteStates";

import {
  EMAIL_CHANGE_VERIFICATION_PATH,
} from "../utils/emailChangeVerification";

import {
  getEmailChangeVerification,
} from "../services/emailChangeVerificationSession";

import {
  getWorkspaceInvitation,
  WORKSPACE_INVITATION_PATH,
} from "../services/workspaceInvitationVerificationSession";

const Login = lazy(() => import("../pages/Login"));

export default function LoginRoute() {
  const { status } = useAuth();
  const location = useLocation();

  useLayoutEffect(() => {
    if (status === "anonymous") {
      markAccountAdditionLoginReached();
    }
  }, [status]);

  if (status === "loading") {
    return <PageLoader />;
  }

  if (status === "authenticated") {
    const verificationRequested =
      location.state?.from === EMAIL_CHANGE_VERIFICATION_PATH &&
      getEmailChangeVerification() !== null;

    const invitationRequested =
      location.state?.from === WORKSPACE_INVITATION_PATH &&
      getWorkspaceInvitation() !== null;

    if (invitationRequested) {
      return <Navigate to={WORKSPACE_INVITATION_PATH} replace />;
    }

    return (
      <Navigate
        to={
          verificationRequested
            ? EMAIL_CHANGE_VERIFICATION_PATH
            : "/"
        }
        replace
      />
    );
  }

  return (
    <Suspense fallback={<PageLoader />}>
      <Login />
    </Suspense>
  );
}
