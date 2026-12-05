import type { FormEvent } from "react";

import Button from "../../ui/Button";
import Input from "../../ui/Input";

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
    field: keyof RegisterAccountRequest,
    value: string,
  ) {
    onChange({ ...values, [field]: value });
  }

  return (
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
        value={values.email}
        disabled={submitting}
        onChange={(event) => update("email", event.target.value)}
      />

      <Input
        label="Workspace name"
        name="workspaceName"
        autoComplete="organization"
        maxLength={120}
        required
        value={values.workspaceName}
        disabled={submitting}
        onChange={(event) => update("workspaceName", event.target.value)}
      />

      <Input
        label="Password"
        name="password"
        type="password"
        autoComplete="new-password"
        minLength={14}
        maxLength={128}
        required
        helperText="Use 14 to 128 characters with at least four distinct characters."
        value={values.password}
        disabled={submitting}
        onChange={(event) => update("password", event.target.value)}
      />

      <Input
        label="Confirm password"
        name="confirmPassword"
        type="password"
        autoComplete="new-password"
        minLength={14}
        maxLength={128}
        required
        value={values.confirmPassword}
        disabled={submitting}
        error={
          values.confirmPassword &&
          values.password !== values.confirmPassword
            ? "Passwords do not match."
            : undefined
        }
        onChange={(event) => update("confirmPassword", event.target.value)}
      />

      {error && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {error}
        </p>
      )}

      <Button
        type="submit"
        loading={submitting}
        disabled={!isValidRegistrationRequest(values)}
        className="w-full"
      >
        Create account
      </Button>
    </form>
  );
}
