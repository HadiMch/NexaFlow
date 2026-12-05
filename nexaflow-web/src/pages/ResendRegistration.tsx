import { useState, type FormEvent } from "react";
import { Link } from "react-router";
import { MailCheck, Mail } from "lucide-react";

import VerificationLayout from "../components/account/VerificationLayout";
import Button from "../components/ui/Button";
import Input from "../components/ui/Input";

import useRegistrationResend from "../hooks/useRegistrationResend";

import {
  isValidRegistrationEmail,
} from "../utils/accountRegistrationValidation";

export default function ResendRegistration() {
  const resend = useRegistrationResend();

  const [email, setEmail] = useState("");

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (await resend.submit(email)) {
      setEmail("");
    }
  }

  return (
    <VerificationLayout>
      {resend.completed ? (
        <>
          <MailCheck
            size={36}
            className="text-emerald-500"
            aria-hidden="true"
          />

          <h1 className="nf-text-primary text-2xl font-bold">
            Check your email
          </h1>

          <p role="status" className="nf-text-secondary text-sm">
            If the account is eligible, a verification email will be sent.
            Check your inbox and spam folder.
          </p>
        </>
      ) : (
        <>
          <Mail
            size={36}
            className="text-indigo-500"
            aria-hidden="true"
          />

          <h1 className="nf-text-primary text-2xl font-bold">
            Resend verification email
          </h1>

          <p className="nf-text-secondary text-sm">
            Enter the email address used during registration.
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
              required
              value={email}
              disabled={resend.submitting}
              onChange={(event) => setEmail(event.target.value)}
            />

            {resend.error && (
              <p role="alert" className="text-sm text-red-600 dark:text-red-400">
                {resend.error}
              </p>
            )}

            <Button
              type="submit"
              loading={resend.submitting}
              disabled={!isValidRegistrationEmail(email)}
              className="w-full"
            >
              Send verification email
            </Button>
          </form>
        </>
      )}

      <Link
        to="/register"
        className="nf-focusable text-sm font-semibold text-indigo-500"
      >
        Back to registration
      </Link>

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
