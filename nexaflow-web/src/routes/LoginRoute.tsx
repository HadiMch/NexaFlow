import { lazy, Suspense } from "react";
import { Navigate } from "react-router";
import { useAuth } from "../context/AuthContext";
import { PageLoader } from "./RouteStates";

const Login = lazy(() => import("../pages/Login"));

export default function LoginRoute() {
  const { status } = useAuth();

  if (status === "loading") {
    return <PageLoader />;
  }

  if (status === "authenticated") {
    return <Navigate to="/" replace />;
  }

  return (
    <Suspense fallback={<PageLoader />}>
      <Login />
    </Suspense>
  );
}
