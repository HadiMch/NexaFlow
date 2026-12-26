import { useState, type FormEvent } from "react";
import { Link } from "react-router";
import { ShieldCheck, ShieldAlert } from "lucide-react";

import VerificationLayout from "../components/account/VerificationLayout";
import Input from "../components/ui/Input";
import Button from "../components/ui/Button";

import useRegistrationConfirmation from "../hooks/useRegistrationConfirmation";

import {
  getRegistrationVerification,
} from "../services/accountRegistrationVerificationSession";

import {
  isValidRegistrationPassword,
} from "../utils/accountRegistrationValidation";

export default function ConfirmRegistration() {
  const confirmation = useRegistrationConfirmation();

  const verification = getRegistrationVerification();

  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");

  const passwordsMatch =
    password.length > 0 && password === confirmPassword;

  const passwordValid = isValidRegistrationPassword(password);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (
      confirmation.submitting ||
      !verification ||
      !passwordValid ||
      !passwordsMatch
    ) {
      return;
    }

    await confirmation.submit(password);
  }

  return (
    <VerificationLayout>
      {confirmation.completed ? (
        <>
          <ShieldCheck
            size={40}
            className="text-emerald-500"
            aria-hidden="true"
          />

          <h1 className="nf-text-primary text-2xl font-bold">
            Account verified successfully
          </h1>

          <p role="status" className="nf-text-secondary text-sm">
            Your NexaFlow account is ready. Sign in to continue.
          </p>

          <Link
            to="/login"
            replace
            className="nf-focusable inline-flex w-full justify-center rounded-lg bg-indigo-600 px-4 py-3 text-sm font-semibold text-white hover:bg-indigo-700"
          >
            Continue to sign in
          </Link>
        </>
      ) : !verification ? (
        <>
          <ShieldAlert
            size={40}
            className="text-amber-500"
            aria-hidden="true"
          />

          <h1 className="nf-text-primary text-2xl font-bold">
            Verification link unavailable
          </h1>

          <p role="alert" className="nf-text-secondary text-sm">
            This verification link is invalid, expired or has already been
            used. Request another verification email if your account is
            still eligible.
          </p>

          <Link
            to="/register/resend"
            className="nf-focusable text-sm font-semibold text-indigo-500"
          >
            Request another verification email
          </Link>
        </>
      ) : (
        <>
          <ShieldCheck
            size={40}
            className="text-indigo-500"
            aria-hidden="true"
          />

          <h1 className="nf-text-primary text-2xl font-bold">
            Verify your NexaFlow account
          </h1>

          <p className="nf-text-secondary text-sm">
            Create your account password to complete email verification.
          </p>

          <form
            onSubmit={handleSubmit}
            className="w-full space-y-5 text-left"
          >
            <Input
              label="Password"
              name="password"
              type="password"
              autoComplete="new-password"
              minLength={14}
              maxLength={128}
              required
              disabled={confirmation.submitting}
              value={password}
              helperText="Use 14–128 characters, at least four distinct characters, and no control characters."
              onChange={(event) => setPassword(event.target.value)}
            />

            <Input
              label="Confirm password"
              name="confirmPassword"
              type="password"
              autoComplete="new-password"
              minLength={14}
              maxLength={128}
              required
              disabled={confirmation.submitting}
              value={confirmPassword}
              onChange={(event) => setConfirmPassword(event.target.value)}
            />

            {confirmPassword.length > 0 && !passwordsMatch && (
              <p role="alert" className="text-sm text-red-600 dark:text-red-400">
                Passwords do not match.
              </p>
            )}

            {password.length > 0 && !passwordValid && (
              <p role="alert" className="text-sm text-red-600 dark:text-red-400">
                Password does not meet the security requirements.
              </p>
            )}

            {confirmation.error && (
              <p role="alert" className="text-sm text-red-600 dark:text-red-400">
                {confirmation.error}
              </p>
            )}

            <Button
              type="submit"
              loading={confirmation.submitting}
              disabled={!passwordValid || !passwordsMatch}
              className="w-full"
            >
              Verify account
            </Button>
          </form>
        </>
      )}

      <Link
        to="/login"
        replace
        className="nf-focusable text-sm font-semibold text-indigo-500"
      >
        Back to sign in
      </Link>
    </VerificationLayout>
  );
}
