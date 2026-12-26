import type { FormEvent } from "react";
import { ArrowRight, ShieldCheck, UserRound, Mail, Layers3 } from "lucide-react";

import Button from "../../ui/Button";
import Input from "../../ui/Input";
import RegistrationPasswordRequirements from "./RegistrationPasswordRequirements";
import RegistrationProfilePhoto from "../RegistrationProfilePhoto";
import RegistrationPasswordField from "./RegistrationPasswordField";

import type {
  RegisterAccountRequest,
} from "../../../types/accountRegistration";

import {
  isValidRegistrationRequest,
} from "../../../utils/accountRegistrationValidation";

interface RegistrationFormProps {
  values: RegisterAccountRequest;
  submitting: boolean;
  error: string;
  onChange: (values: RegisterAccountRequest) => void;
  onSubmit: () => Promise<void>;
}

export default function RegistrationForm({
  values,
  submitting,
  error,
  onChange,
  onSubmit,
}: RegistrationFormProps) {
  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (!submitting && isValidRegistrationRequest(values)) {
      await onSubmit();
    }
  }

  function update(
    field: "displayName" | "email" | "password" |
      "confirmPassword" | "workspaceName",
    value: string,
  ) {
    onChange({ ...values, [field]: value });
  }

  const validLength =
    values.password.length >= 14 &&
    values.password.length <= 128;

  const validDistinctCharacters =
    new Set(values.password.split("")).size >= 4;

  const passwordsMatch =
    values.password.length > 0 &&
    values.password === values.confirmPassword;

  return (
    <form
      onSubmit={handleSubmit}
      className="nf-registration-form w-full text-left"
    >
      <fieldset className="nf-registration-section">
        <legend className="sr-only">Personal information</legend>

        <RegistrationProfilePhoto
          photo={values.profilePhoto ?? null}
          disabled={submitting}
          onChange={(profilePhoto) =>
            onChange({ ...values, profilePhoto })
          }
        />

        <div className="nf-registration-identity-grid">
          <Input
          label="Display name"
          leadingIcon={<UserRound size={17} strokeWidth={1.7} aria-hidden="true" />}
          name="displayName"
          autoComplete="nickname"
          placeholder="Enter your display name"
          maxLength={100}
          required
          value={values.displayName ?? ""}
          disabled={submitting}
          className="nf-auth-field"
          onChange={(event) =>
            update("displayName", event.target.value)
          }
        />

          <Input
          label="Email address"
          leadingIcon={<Mail size={17} strokeWidth={1.7} aria-hidden="true" />}
          name="email"
          type="email"
          autoComplete="email"
          placeholder="you@company.com"
          maxLength={254}
          required
          value={values.email}
          disabled={submitting}
          className="nf-auth-field"
          onChange={(event) =>
            update("email", event.target.value)
          }
        />
        </div>
      </fieldset>

      <fieldset className="nf-registration-section">
        <legend className="sr-only">Account credentials</legend>



        <div className="grid min-w-0 grid-cols-1 gap-4 sm:grid-cols-2">
          <RegistrationPasswordField
            label="Password"
            name="password"
            value={values.password}
            disabled={submitting}
            onChange={(value) => update("password", value)}
          />

          <RegistrationPasswordField
            label="Confirm password"
            name="confirmPassword"
            value={values.confirmPassword}
            disabled={submitting}
            onChange={(value) =>
              update("confirmPassword", value)
            }
          />
        </div>

        <RegistrationPasswordRequirements
          validLength={validLength}
          validDistinctCharacters={validDistinctCharacters}
          passwordsMatch={passwordsMatch}
        />
      </fieldset>

      <fieldset className="nf-registration-section">
        <legend className="sr-only">Business workspace</legend>

        <Input
          label="Workspace name (optional)"
          leadingIcon={<Layers3 size={17} strokeWidth={1.7} aria-hidden="true" />}
          name="workspaceName"
          autoComplete="organization"
          placeholder="Enter your business or workspace name"
          maxLength={120}
          value={values.workspaceName}
          disabled={submitting}
          className="nf-auth-field"
          onChange={(event) =>
            update("workspaceName", event.target.value)
          }
        />
      </fieldset>

      {error && (
        <p
          role="alert"
          className="rounded-xl border border-red-500/25 bg-red-500/5 p-3 text-sm text-red-600 dark:text-red-400"
        >
          {error}
        </p>
      )}

      <Button
        type="submit"
        loading={submitting}
        disabled={submitting || !isValidRegistrationRequest(values)}
        className="nf-auth-submit w-full"
      >
        Create account
        <ArrowRight size={17} aria-hidden="true" />
      </Button>

      <div className="nf-registration-security-note">
        <ShieldCheck size={17} aria-hidden="true" />
        <span>Email verification is required before signing in.</span>
      </div>
    </form>
  );
}
