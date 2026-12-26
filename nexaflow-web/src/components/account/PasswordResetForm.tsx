import { useState, type FormEvent } from "react";
import { Eye, EyeOff } from "lucide-react";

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

  const [showNewPassword, setShowNewPassword] = useState(false);
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    await recovery.submit();
  }

  return (
    <form
      onSubmit={handleSubmit}
      className="w-full space-y-5 text-left"
    >
      <div className="relative">
        <Input
          label="New password"
          name="newPassword"
          type={showNewPassword ? "text" : "password"}
          autoComplete="new-password"
          autoCapitalize="none"
          spellCheck={false}
          required
          minLength={MIN_PASSWORD_LENGTH}
          maxLength={MAX_PASSWORD_LENGTH}
          disabled={recovery.submitting}
          value={recovery.newPassword}
          className="nf-auth-field pr-12"
          onChange={(event) =>
            recovery.setNewPassword(event.target.value)
          }
        />

        <button
          type="button"
          disabled={recovery.submitting}
          aria-label={showNewPassword ? "Hide new password" : "Show new password"}
          aria-pressed={showNewPassword}
          onClick={() => setShowNewPassword((current) => !current)}
          className="nf-auth-password-toggle nf-focusable absolute right-1.5 top-[2.1rem] inline-flex h-10 w-10 items-center justify-center text-[var(--nf-text-muted)]"
        >
          {showNewPassword ? (
            <EyeOff size={19} aria-hidden="true" />
          ) : (
            <Eye size={19} aria-hidden="true" />
          )}
        </button>
      </div>

      <div className="relative">
        <Input
          label="Confirm new password"
          name="confirmNewPassword"
          type={showConfirmPassword ? "text" : "password"}
          autoComplete="new-password"
          autoCapitalize="none"
          spellCheck={false}
          required
          maxLength={MAX_PASSWORD_LENGTH}
          disabled={recovery.submitting}
          value={recovery.confirmNewPassword}
          className="nf-auth-field pr-12"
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

        <button
          type="button"
          disabled={recovery.submitting}
          aria-label={showConfirmPassword ? "Hide confirmation password" : "Show confirmation password"}
          aria-pressed={showConfirmPassword}
          onClick={() => setShowConfirmPassword((current) => !current)}
          className="nf-auth-password-toggle nf-focusable absolute right-1.5 top-[2.1rem] inline-flex h-10 w-10 items-center justify-center text-[var(--nf-text-muted)]"
        >
          {showConfirmPassword ? (
            <EyeOff size={19} aria-hidden="true" />
          ) : (
            <Eye size={19} aria-hidden="true" />
          )}
        </button>
      </div>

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
        <p
          role="alert"
          className="text-sm"
          style={{ color: "var(--nf-danger)" }}
        >
          {recovery.error}
        </p>
      )}

      <div className="flex flex-col-reverse gap-3 sm:flex-row sm:justify-end">
        <Button
          variant="outline"
          type="button"
          disabled={recovery.submitting}
          onClick={onCancel}
          className="w-full sm:w-auto"
        >
          Cancel
        </Button>

        <Button
          type="submit"
          loading={recovery.submitting}
          disabled={!recovery.validation.isValid}
          className="w-full sm:w-auto"
        >
          Reset password
        </Button>
      </div>
    </form>
  );
}
