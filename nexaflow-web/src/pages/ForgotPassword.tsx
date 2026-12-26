import type { FormEvent } from "react";

import { Link } from "react-router";
import { MailCheck, LockKeyhole } from "lucide-react";

import Button from "../components/ui/Button";
import Input from "../components/ui/Input";
import VerificationLayout from "../components/account/VerificationLayout";

import usePasswordResetRequest from "../hooks/usePasswordResetRequest";

export default function ForgotPassword() {
  const recovery = usePasswordResetRequest();

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    await recovery.submit();
  }

  return (
    <VerificationLayout>
      {recovery.completed ? (
        <MailCheck
          size={36}
          className="text-emerald-500"
          aria-hidden="true"
        />
      ) : (
        <LockKeyhole
          size={36}
          className="text-indigo-500"
          aria-hidden="true"
        />
      )}

      <h1 className="nf-text-primary text-2xl font-bold">
        {recovery.completed ? "Check your email" : "Forgot your password?"}
      </h1>

      {recovery.completed ? (
        <p role="status" className="nf-text-secondary text-sm">
          If an eligible account exists, password reset instructions
          will be sent. Check your inbox and spam folder.
        </p>
      ) : (
        <>
          <p className="nf-text-secondary text-sm">
            Enter your account email address to request a secure
            password reset link.
          </p>

          <form
            onSubmit={handleSubmit}
            className="w-full space-y-5 text-left"
          >
            <Input
              label="Email address"
              name="email"
              type="email"
              autoComplete="email"
              maxLength={254}
              className="nf-auth-field"
              required
              value={recovery.email}
              disabled={recovery.submitting}
              onChange={(event) =>
                recovery.setEmail(event.target.value)
              }
            />

            {recovery.error && (
              <p
                role="alert"
                className="text-sm"
                style={{ color: "var(--nf-danger)" }}
              >
                {recovery.error}
              </p>
            )}

            <Button
              type="submit"
              loading={recovery.submitting}
              disabled={!recovery.isValid}
              className="w-full"
            >
              Send recovery instructions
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
