import { lazy, Suspense } from "react";
import { Navigate, useLocation } from "react-router";
import { useAuth } from "../context/AuthContext";
import { PageLoader } from "./RouteStates";

import {
  EMAIL_CHANGE_VERIFICATION_PATH,
} from "../utils/emailChangeVerification";

import {
  getEmailChangeVerification,
} from "../services/emailChangeVerificationSession";

const Login = lazy(() => import("../pages/Login"));

export default function LoginRoute() {
  const { status } = useAuth();
  const location = useLocation();

  if (status === "loading") {
    return <PageLoader />;
  }

  if (status === "authenticated") {
    const verificationRequested =
      location.state?.from === EMAIL_CHANGE_VERIFICATION_PATH &&
      getEmailChangeVerification() !== null;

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
