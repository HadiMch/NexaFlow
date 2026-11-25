import type { FormEvent } from "react";

import { LockKeyhole, TriangleAlert } from "lucide-react";

import Input from "../ui/Input";
import Button from "../ui/Button";
import PasswordRequirements from "./PasswordRequirements";

import useAccountPassword from "../../hooks/useAccountPassword";

import {
  MIN_PASSWORD_LENGTH,
  MAX_PASSWORD_LENGTH,
} from "../../utils/passwordValidation";

export default function AccountPasswordForm() {
  const {
    currentPassword,
    setCurrentPassword,
    newPassword,
    setNewPassword,
    confirmNewPassword,
    setConfirmNewPassword,
    saving,
    error,
    validation,
    hasPasswordInput,
    reset,
    changePassword,
  } = useAccountPassword();

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    await changePassword();
  }

  return (
    <section className="nf-surface space-y-6 p-5 sm:p-6">
      <header className="flex items-center gap-3">
        <LockKeyhole size={22} className="text-indigo-500" aria-hidden="true" />

        <div>
          <h2 className="nf-text-primary text-lg font-semibold">
            Change password
          </h2>

          <p className="nf-text-muted text-sm">
            Keep your account protected with a strong password.
          </p>
        </div>
      </header>

      <div className="flex items-start gap-3 rounded-xl border border-amber-500/30 bg-amber-500/10 p-4">
        <TriangleAlert
          size={19}
          className="shrink-0 text-amber-500"
          aria-hidden="true"
        />

        <p className="nf-text-secondary text-sm">
          Changing your password will sign you out of all existing sessions. You
          will need to sign in again using your new password.
        </p>
      </div>

      <form onSubmit={handleSubmit} className="space-y-5">
        <Input
          label="Current password"
          name="currentPassword"
          type="password"
          autoComplete="current-password"
          value={currentPassword}
          maxLength={MAX_PASSWORD_LENGTH}
          onChange={(event) => setCurrentPassword(event.target.value)}
          disabled={saving}
          required
        />

        <Input
          label="New password"
          name="newPassword"
          type="password"
          autoComplete="new-password"
          value={newPassword}
          minLength={MIN_PASSWORD_LENGTH}
          maxLength={MAX_PASSWORD_LENGTH}
          onChange={(event) => setNewPassword(event.target.value)}
          disabled={saving}
          required
        />

        <Input
          label="Confirm new password"
          name="confirmNewPassword"
          type="password"
          autoComplete="new-password"
          value={confirmNewPassword}
          maxLength={MAX_PASSWORD_LENGTH}
          onChange={(event) => setConfirmNewPassword(event.target.value)}
          error={
            confirmNewPassword && !validation.passwordsMatch
              ? "Passwords do not match."
              : undefined
          }
          disabled={saving}
          required
        />

        <PasswordRequirements
          meetsLengthRequirement={validation.meetsLengthRequirement}
          meetsUniqueCharacterRequirement={
            validation.meetsUniqueCharacterRequirement
          }
          passwordIsDifferent={
            validation.passwordIsDifferent && newPassword.length > 0
          }
          passwordsMatch={validation.passwordsMatch && newPassword.length > 0}
        />

        {error && (
          <p role="alert" className="text-sm text-red-600 dark:text-red-400">
            {error}
          </p>
        )}

        <div className="flex flex-wrap justify-end gap-3">
          <Button
            type="button"
            variant="outline"
            disabled={saving || !hasPasswordInput}
            onClick={reset}
          >
            Reset passwords
          </Button>

          <Button
            type="submit"
            loading={saving}
            disabled={!validation.isValid}
            icon={<LockKeyhole size={16} />}
          >
            Change password
          </Button>
        </div>
      </form>
    </section>
  );
}
