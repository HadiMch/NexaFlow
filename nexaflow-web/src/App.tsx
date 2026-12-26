import { BrowserRouter } from "react-router";
import ThemeProvider from "./context/ThemeProvider";
import ToastProvider from "./context/ToastProvider";
import AuthProvider from "./context/AuthProvider";
import AppRoutes from "./routes/AppRoutes";
import EmailChangeVerificationLifecycle from "./routes/EmailChangeVerificationLifecycle";
import PasswordResetVerificationLifecycle from "./routes/PasswordResetVerificationLifecycle";
import WorkspaceInvitationLifecycle from "./routes/WorkspaceInvitationLifecycle";
import RegistrationVerificationLifecycle from "./routes/RegistrationVerificationLifecycle";
import "./styles/design-system.css";

export default function App() {
  return (
    <ThemeProvider>
      <ToastProvider>
        <BrowserRouter>
          <AuthProvider>
            <EmailChangeVerificationLifecycle />
            <PasswordResetVerificationLifecycle />
            <RegistrationVerificationLifecycle />
            <WorkspaceInvitationLifecycle />
            <AppRoutes />
          </AuthProvider>
        </BrowserRouter>
      </ToastProvider>
    </ThemeProvider>
  );
}
