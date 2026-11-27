import type { FormEvent } from "react";

import Input from "../ui/Input";
import Button from "../ui/Button";
import PasswordRequirements from "./PasswordRequirements";

import usePasswordResetConfirmation from "../../hooks/usePasswordResetConfirmation";

import type {
  PasswordResetVerification,
} from "../../types/passwordRecovery";

import {
  MIN_PASSWORD_LENGTH,
  MAX_PASSWORD_LENGTH,
} from "../../utils/passwordValidation";

interface PasswordResetFormProps {
  verification: PasswordResetVerification;
  onCompleted: (generation: number) => void;
  onCancel: () => void;
}

export default function PasswordResetForm({
  verification,
  onCompleted,
  onCancel,
}: PasswordResetFormProps) {
  const recovery = usePasswordResetConfirmation(
    verification,
    onCompleted,
  );

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    await recovery.submit();
  }

  return (
    <form
      onSubmit={handleSubmit}
      className="w-full space-y-5 text-left"
    >
      <Input
        label="New password"
        name="newPassword"
        type="password"
        autoComplete="new-password"
        required
        minLength={MIN_PASSWORD_LENGTH}
        maxLength={MAX_PASSWORD_LENGTH}
        disabled={recovery.submitting}
        value={recovery.newPassword}
        onChange={(event) =>
          recovery.setNewPassword(event.target.value)
        }
      />

      <Input
        label="Confirm new password"
        name="confirmNewPassword"
        type="password"
        autoComplete="new-password"
        required
        maxLength={MAX_PASSWORD_LENGTH}
        disabled={recovery.submitting}
        value={recovery.confirmNewPassword}
        onChange={(event) =>
          recovery.setConfirmNewPassword(event.target.value)
        }
        error={
          recovery.confirmNewPassword &&
          !recovery.validation.passwordsMatch
            ? "Passwords do not match."
            : undefined
        }
      />

      <PasswordRequirements
        meetsLengthRequirement={
          recovery.validation.meetsLengthRequirement
        }
        meetsUniqueCharacterRequirement={
          recovery.validation.meetsUniqueCharacterRequirement
        }
        passwordsMatch={
          recovery.validation.passwordsMatch &&
          recovery.newPassword.length > 0
        }
      />

      {recovery.error && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {recovery.error}
        </p>
      )}

      <div className="flex flex-wrap justify-end gap-3">
        <Button
          variant="outline"
          type="button"
          disabled={recovery.submitting}
          onClick={onCancel}
        >
          Cancel
        </Button>

        <Button
          type="submit"
          loading={recovery.submitting}
          disabled={!recovery.validation.isValid}
        >
          Reset password
        </Button>
      </div>
    </form>
  );
}
