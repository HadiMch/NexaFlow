import { lazy, Suspense } from "react";
import { Route, Routes } from "react-router";
import AppLayout from "../components/layout/AppLayout";
import LoginRoute from "./LoginRoute";
import ProtectedRoute from "./ProtectedRoute";
import { NotFound, PageLoader } from "./RouteStates";

const Dashboard = lazy(() => import("../pages/Dashboard"));
const Customers = lazy(() => import("../pages/Customers"));
const Inventory = lazy(() => import("../pages/Inventory"));
const Tasks = lazy(() => import("../pages/Tasks"));
const Analytics = lazy(() => import("../pages/Analytics"));
const AiAssistant = lazy(() => import("../pages/AiAssistant"));
const Workspaces = lazy(() => import("../pages/Workspaces"));
const Account = lazy(() => import("../pages/Account"));
const Security = lazy(() => import("../pages/Security"));
const ConfirmEmailChange = lazy(
  () => import("../pages/ConfirmEmailChange"),
);

const ForgotPassword = lazy(() => import("../pages/ForgotPassword"));
const ResetPassword = lazy(() => import("../pages/ResetPassword"));

const Register = lazy(() => import("../pages/Register"));
const ResendRegistration = lazy(() => import("../pages/ResendRegistration"));
const ConfirmRegistration = lazy(
  () => import("../pages/ConfirmRegistration"),
);

const WorkspaceInvitation = lazy(
  () => import("../pages/WorkspaceInvitation"),
);

function LazyPage({ children }: { children: React.ReactNode }) {
  return <Suspense fallback={<PageLoader />}>{children}</Suspense>;
}

export default function AppRoutes() {
  return (
    <Routes>
      <Route path="/login" element={<LoginRoute />} />

      <Route
        path="/register"
        element={
          <LazyPage>
            <Register />
          </LazyPage>
        }
      />

      <Route
        path="/register/resend"
        element={
          <LazyPage>
            <ResendRegistration />
          </LazyPage>
        }
      />

      <Route
        path="/account/verify-registration"
        element={
          <LazyPage>
            <ConfirmRegistration />
          </LazyPage>
        }
      />

      <Route
        path="/forgot-password"
        element={
          <LazyPage>
            <ForgotPassword />
          </LazyPage>
        }
      />

      <Route
        path="/account/reset-password"
        element={
          <LazyPage>
            <ResetPassword />
          </LazyPage>
        }
      />

      <Route
        path="/account/confirm-email-change"
        element={
          <LazyPage>
            <ConfirmEmailChange />
          </LazyPage>
        }
      />

      <Route
        path="/workspaces/invitation"
        element={
          <LazyPage>
            <WorkspaceInvitation />
          </LazyPage>
        }
      />

      <Route element={<ProtectedRoute />}>
        <Route element={<AppLayout />}>
          <Route
            index
            element={
              <LazyPage>
                <Dashboard />
              </LazyPage>
            }
          />

          <Route
            path="/customers"
            element={
              <LazyPage>
                <Customers />
              </LazyPage>
            }
          />

          <Route
            path="/inventory"
            element={
              <LazyPage>
                <Inventory />
              </LazyPage>
            }
          />

          <Route
            path="/tasks"
            element={
              <LazyPage>
                <Tasks />
              </LazyPage>
            }
          />

          <Route
            path="/analytics"
            element={
              <LazyPage>
                <Analytics />
              </LazyPage>
            }
          />

          <Route
            path="/ai-assistant"
            element={
              <LazyPage>
                <AiAssistant />
              </LazyPage>
            }
          />

          <Route
            path="/account"
            element={
              <LazyPage>
                <Account />
              </LazyPage>
            }
          />

          <Route
            path="/workspaces"
            element={
              <LazyPage>
                <Workspaces />
              </LazyPage>
            }
          />
          <Route
            path="/security"
            element={
              <LazyPage>
                <Security />
              </LazyPage>
            }
          />

          <Route path="*" element={<NotFound />} />
        </Route>
      </Route>
    </Routes>
  );
}