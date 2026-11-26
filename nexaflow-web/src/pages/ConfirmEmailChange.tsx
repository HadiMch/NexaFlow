import { Link, useNavigate } from "react-router";
import { MailCheck, ShieldCheck, TriangleAlert } from "lucide-react";

import Button from "../components/ui/Button";
import VerificationLayout from "../components/account/VerificationLayout";

import { useAuth } from "../context/AuthContext";
import useEmailChangeConfirmation from "../hooks/useEmailChangeConfirmation";

import { PageLoader, SessionError } from "../routes/RouteStates";

import {
  EMAIL_CHANGE_VERIFICATION_PATH,
} from "../utils/emailChangeVerification";

export default function ConfirmEmailChange() {
  const { status, user } = useAuth();
  const navigate = useNavigate();

  const {
    hasVerification,
    confirming,
    completed,
    error,
    confirm,
    discard,
  } = useEmailChangeConfirmation();

  function handleCancel() {
    discard();

    navigate(
      status === "authenticated" ? "/account" : "/login",
      { replace: true },
    );
  }

  if (completed) {
    return (
      <VerificationLayout>
        <MailCheck
          size={36}
          className="text-emerald-500"
          aria-hidden="true"
        />

        <h1 className="nf-text-primary text-2xl font-bold">
          Email address changed
        </h1>

        <p className="nf-text-secondary text-sm">
          Your email address has been updated successfully.
          Sign in using your new email address.
        </p>

        <Link
          to="/login"
          replace
          className="nf-button-primary nf-focusable rounded-xl px-5 py-3 text-sm font-semibold"
        >
          Sign in with your new email
        </Link>
      </VerificationLayout>
    );
  }

  if (status === "loading") {
    return <PageLoader />;
  }

  if (status === "error") {
    return <SessionError />;
  }

  if (!hasVerification) {
    return (
      <VerificationLayout>
        <TriangleAlert
          size={36}
          className="text-amber-500"
          aria-hidden="true"
        />

        <h1 className="nf-text-primary text-2xl font-bold">
          Verification link unavailable
        </h1>

        <p className="nf-text-secondary text-sm">
          Open the original verification link from your email.
          If it has expired, request a new email change.
        </p>

        <Link
          to={status === "authenticated" ? "/account" : "/login"}
          replace
          className="nf-button-primary nf-focusable rounded-xl px-5 py-3 text-sm font-semibold"
        >
          {status === "authenticated" ? "My Account" : "Sign in"}
        </Link>
      </VerificationLayout>
    );
  }

  if (status !== "authenticated" || !user) {
    return (
      <VerificationLayout>
        <ShieldCheck
          size={36}
          className="text-indigo-500"
          aria-hidden="true"
        />

        <h1 className="nf-text-primary text-2xl font-bold">
          Sign in to verify your email
        </h1>

        <p className="nf-text-secondary text-sm">
          Sign in using the account that requested this email change.
          Your email has not been changed yet.
        </p>

        <Link
          to="/login"
          state={{ from: EMAIL_CHANGE_VERIFICATION_PATH }}
          replace
          className="nf-button-primary nf-focusable rounded-xl px-5 py-3 text-sm font-semibold"
        >
          Continue to sign in
        </Link>

        <Button variant="outline" onClick={handleCancel}>
          Cancel
        </Button>
      </VerificationLayout>
    );
  }

  return (
    <VerificationLayout>
      <ShieldCheck
        size={36}
        className="text-indigo-500"
        aria-hidden="true"
      />

      <h1 className="nf-text-primary text-2xl font-bold">
        Confirm email change
      </h1>

      <p className="nf-text-secondary break-all text-sm">
        Signed in as {user.email}
      </p>

      <p className="nf-text-secondary text-sm">
        Confirm that you want to complete this email change.
        All existing sessions will be signed out.
      </p>

      {error && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {error}
        </p>
      )}

      <div className="flex flex-wrap justify-center gap-3">
        <Button
          variant="outline"
          disabled={confirming}
          onClick={handleCancel}
        >
          Cancel
        </Button>

        <Button
          loading={confirming}
          disabled={confirming}
          onClick={() => void confirm()}
        >
          Confirm email change
        </Button>
      </div>
    </VerificationLayout>
  );
}
