import { BrowserRouter } from "react-router";
import ThemeProvider from "./context/ThemeProvider";
import ToastProvider from "./context/ToastProvider";
import AuthProvider from "./context/AuthProvider";
import AppRoutes from "./routes/AppRoutes";
import EmailChangeVerificationLifecycle from "./routes/EmailChangeVerificationLifecycle";
import "./styles/design-system.css";

export default function App() {
  return (
    <ThemeProvider>
      <ToastProvider>
        <BrowserRouter>
          <AuthProvider>
            <EmailChangeVerificationLifecycle />
            <AppRoutes />
          </AuthProvider>
        </BrowserRouter>
      </ToastProvider>
    </ThemeProvider>
  );
}
