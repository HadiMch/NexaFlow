import type { FormEvent } from "react";
import { Mail, TriangleAlert } from "lucide-react";

import Input from "../ui/Input";
import Button from "../ui/Button";

import useAccountEmailChange from "../../hooks/useAccountEmailChange";

import { MAX_EMAIL_LENGTH } from "../../utils/emailChangeValidation";
import { MAX_PASSWORD_LENGTH } from "../../utils/passwordValidation";

interface AccountEmailChangeFormProps {
  currentEmail: string;
}

export default function AccountEmailChangeForm({
  currentEmail,
}: AccountEmailChangeFormProps) {
  const {
    newEmail,
    setNewEmail,
    currentPassword,
    setCurrentPassword,
    saving,
    error,
    expiresAt,
    requestedEmail,
    validation,
    hasInput,
    reset,
    requestEmailChange,
  } = useAccountEmailChange(currentEmail);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    await requestEmailChange();
  }

  return (
    <section className="nf-surface space-y-6 p-5 sm:p-6">
      <header className="flex items-center gap-3">
        <Mail size={22} className="text-indigo-500" aria-hidden="true" />

        <div>
          <h2 className="nf-text-primary text-lg font-semibold">
            Change email address
          </h2>

          <p className="nf-text-muted text-sm">
            Update the email address associated with your account.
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
          Your current email will remain active until you verify the new
          address. Completing the change will sign you out of all existing
          sessions.
        </p>
      </div>

      <form onSubmit={handleSubmit} className="space-y-5">
        <Input
          label="Current email address"
          value={currentEmail}
          type="email"
          readOnly
        />

        <Input
          label="New email address"
          name="newEmail"
          type="email"
          autoComplete="email"
          value={newEmail}
          maxLength={MAX_EMAIL_LENGTH}
          onChange={(event) => setNewEmail(event.target.value)}
          disabled={saving}
          required
          error={
            newEmail && !validation.emailIsDifferent
              ? "The new email must differ from your current email."
              : undefined
          }
        />

        <Input
          label="Current password"
          name="emailChangeCurrentPassword"
          type="password"
          autoComplete="current-password"
          value={currentPassword}
          maxLength={MAX_PASSWORD_LENGTH}
          onChange={(event) => setCurrentPassword(event.target.value)}
          disabled={saving}
          required
        />

        {error && (
          <p role="alert" className="text-sm text-red-600 dark:text-red-400">
            {error}
          </p>
        )}

        {requestedEmail && expiresAt && (
          <div
            role="status"
            className="space-y-2 rounded-xl border border-emerald-500/30 bg-emerald-500/10 p-4"
          >
            <p className="text-sm font-semibold text-emerald-600 dark:text-emerald-400">
              Verification email sent.
            </p>

            <p className="nf-text-secondary break-all text-sm">
              Check your inbox at {requestedEmail} and follow the
              verification link.
            </p>

            <p className="nf-text-muted text-xs">
              Expires: {new Date(expiresAt).toLocaleString()}
            </p>
          </div>
        )}

        <div className="flex flex-wrap justify-end gap-3">
          <Button
            type="button"
            variant="outline"
            disabled={saving || (!hasInput && !requestedEmail && !error)}
            onClick={reset}
          >
            Reset email change
          </Button>

          <Button
            type="submit"
            loading={saving}
            disabled={saving || !validation.isValid}
            icon={<Mail size={16} />}
          >
            Send verification email
          </Button>
        </div>
      </form>
    </section>
  );
}
