import { useState, useSyncExternalStore } from "react";
import { useNavigate } from "react-router";
import { ShieldCheck } from "lucide-react";

import VerificationLayout from "../components/account/VerificationLayout";
import PasswordResetForm from "../components/account/PasswordResetForm";
import PasswordResetSuccess from "../components/account/PasswordResetSuccess";
import PasswordResetUnavailable from "../components/account/PasswordResetUnavailable";

import { useAuth } from "../context/AuthContext";
import { PageLoader, SessionError } from "../routes/RouteStates";

import {
  getPasswordResetVerification,
  clearPasswordResetVerification,
  subscribeToPasswordResetVerification,
  getPasswordResetVerificationRevision,
} from "../services/passwordResetVerificationSession";

import {
  isCurrentSessionGeneration,
} from "../services/apiSecurity/sessionEvents";

import { broadcastSessionEnd } from "../services/sessionBroadcast";

import {
  FORGOT_PASSWORD_PATH,
} from "../utils/passwordResetVerification";

export default function ResetPassword() {
  const { status, refreshSession } = useAuth();
  const navigate = useNavigate();

  const revision = useSyncExternalStore(
    subscribeToPasswordResetVerification,
    getPasswordResetVerificationRevision,
  );

  const verification = getPasswordResetVerification();

  const [completedRevision, setCompletedRevision] =
    useState<number | null>(null);

  function handleCompleted(generation: number) {
    if (!verification || !isCurrentSessionGeneration(generation)) {
      return;
    }

    if (revision !== getPasswordResetVerificationRevision()) {
      return;
    }

    clearPasswordResetVerification(verification);

    setCompletedRevision(getPasswordResetVerificationRevision());

    broadcastSessionEnd();

    void refreshSession();
  }

  function handleCancel() {
    if (verification) {
      clearPasswordResetVerification(verification);
    }

    navigate(FORGOT_PASSWORD_PATH, { replace: true });
  }

  if (!verification && completedRevision === revision) {
    return (
      <PasswordResetSuccess
        status={status}
        onRetrySession={() => void refreshSession()}
      />
    );
  }

  if (!verification) {
    return <PasswordResetUnavailable />;
  }

  if (status === "loading") {
    return <PageLoader />;
  }

  if (status === "error") {
    return <SessionError />;
  }

  return (
    <VerificationLayout>
      <ShieldCheck
        size={36}
        className="text-indigo-500"
        aria-hidden="true"
      />

      <h1 className="nf-text-primary text-2xl font-bold">
        Reset your password
      </h1>

      <p className="nf-text-secondary text-sm">
        Choose a strong new password. Existing sessions for
        the recovered account will be signed out.
      </p>

      <PasswordResetForm
        key={revision}
        verification={verification}
        onCompleted={handleCompleted}
        onCancel={handleCancel}
      />
    </VerificationLayout>
  );
}
