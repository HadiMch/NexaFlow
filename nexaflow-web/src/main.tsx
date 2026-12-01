import { StrictMode } from "react";
import { createRoot } from "react-dom/client";

import "./index.css";
import App from "./App.tsx";

import {
  removeLegacyChatStorage,
} from "./utils/ai/chatStorage";

import {
  captureEmailChangeVerification,
} from "./services/emailChangeVerificationSession";

import {
  capturePasswordResetVerification,
} from "./services/passwordResetVerificationSession";

import {
  captureWorkspaceInvitation,
} from "./services/workspaceInvitationVerificationSession";

removeLegacyChatStorage();
captureEmailChangeVerification();
capturePasswordResetVerification();
captureWorkspaceInvitation();

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
