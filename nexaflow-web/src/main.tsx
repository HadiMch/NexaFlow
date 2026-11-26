import { StrictMode } from "react";
import { createRoot } from "react-dom/client";

import "./index.css";
import App from "./App.tsx";

import {
  captureEmailChangeVerification,
} from "./services/emailChangeVerificationSession";

captureEmailChangeVerification();

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
