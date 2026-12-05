import { useState } from "react";
import { Link } from "react-router";
import { UserRoundPlus } from "lucide-react";

import VerificationLayout from "../components/account/VerificationLayout";
import RegistrationForm from "../components/account/registration/RegistrationForm";
import RegistrationAccepted from "../components/account/registration/RegistrationAccepted";

import useAccountRegistration from "../hooks/useAccountRegistration";

import type {
  RegisterAccountRequest,
} from "../types/accountRegistration";

function emptyRegistration(): RegisterAccountRequest {
  return {
    email: "",
    password: "",
    confirmPassword: "",
    workspaceName: "",
  };
}

export default function Register() {
  const registration = useAccountRegistration();

  const [values, setValues] = useState<RegisterAccountRequest>(
    emptyRegistration,
  );

  async function handleSubmit(): Promise<void> {
    const accepted = await registration.submit(values);

    setValues((current) =>
      accepted
        ? emptyRegistration()
        : {
            ...current,
            password: "",
            confirmPassword: "",
          },
    );
  }

  return (
    <VerificationLayout>
      {registration.completed ? (
        <RegistrationAccepted />
      ) : (
        <>
          <UserRoundPlus
            size={36}
            className="text-indigo-500"
            aria-hidden="true"
          />

          <h1 className="nf-text-primary text-2xl font-bold">
            Create your NexaFlow account
          </h1>

          <p className="nf-text-secondary text-sm">
            Register your account and create your first business workspace.
            Email verification is required before signing in.
          </p>

          <RegistrationForm
            values={values}
            submitting={registration.submitting}
            error={registration.error}
            onChange={setValues}
            onSubmit={handleSubmit}
          />

          <Link
            to="/register/resend"
            className="nf-focusable text-sm font-semibold text-indigo-500"
          >
            Already registered? Resend verification email
          </Link>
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
