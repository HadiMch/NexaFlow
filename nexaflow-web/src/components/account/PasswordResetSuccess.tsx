import { Link } from "react-router";
import { ShieldCheck } from "lucide-react";

import VerificationLayout from "./VerificationLayout";
import type { AuthStatus } from "../../context/AuthContext";

interface PasswordResetSuccessProps {
  status: AuthStatus;
  onRetrySession: () => void;
}

export default function PasswordResetSuccess({
  status,
  onRetrySession,
}: PasswordResetSuccessProps) {
  return (
    <VerificationLayout>
      <ShieldCheck
        size={36}
        className="text-emerald-500"
        aria-hidden="true"
      />

      <h1 className="nf-text-primary text-2xl font-bold">
        Password reset successfully
      </h1>

      <p role="status" className="nf-text-secondary text-sm">
        Your password has been updated. Existing sessions for
        the recovered account have been revoked.
      </p>

      {status === "loading" ? (
        <p className="nf-text-secondary text-sm">
          Verifying your current session...
        </p>
      ) : status === "error" ? (
        <button
          type="button"
          onClick={onRetrySession}
          className="nf-focusable text-sm font-semibold text-indigo-500"
        >
          Retry session verification
        </button>
      ) : (
        <>
          {status === "authenticated" && (
            <p className="nf-text-secondary text-sm">
              Your current authenticated session remains valid.
              To sign in to another account, sign out first or
              use a separate browser profile.
            </p>
          )}

          <Link
            to={status === "authenticated" ? "/" : "/login"}
            replace
            className="nf-button-primary nf-focusable rounded-xl px-5 py-3 text-sm font-semibold"
          >
            {status === "authenticated"
              ? "Continue to dashboard"
              : "Sign in"}
          </Link>
        </>
      )}
    </VerificationLayout>
  );
}
