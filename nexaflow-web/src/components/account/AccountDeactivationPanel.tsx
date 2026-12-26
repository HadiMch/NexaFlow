import Modal from "../ui/Modal";
import { useState } from "react";
import { AlertTriangle, Eye, EyeOff } from "lucide-react";
import { isAxiosError } from "axios";

import Button from "../ui/Button";
import ConfirmDialog from "../ui/ConfirmDialog";

import { accountDeactivationService } from "../../services/accountDeactivationService";
import { accountPasskeyService } from "../../services/accountPasskeyService";

type VerificationMethod = "authenticator" | "passkey";

function getErrorMessage(error: unknown): string {
  if (isAxiosError(error)) {
    const body = error.response?.data as
      | { code?: string }
      | undefined;

    switch (body?.code) {
      case "workspace_ownership_required":
        return "Transfer ownership of every workspace you own before deactivating your account.";

      case "reauthentication_failed":
        return "Your password or second-factor verification was not accepted.";

      case "verification_unavailable":
      case "passkey_deactivation_unavailable":
        return "The selected verification method is unavailable. Try another method.";

      case "concurrent_modification":
        return "Your account changed during this operation. Refresh and try again.";

      case "invalid_antiforgery_token":
        return "Your security token expired. Refresh the page and try again.";
    }

    if (error.response?.status === 423) {
      return "Your account is temporarily locked. Please wait before trying again.";
    }
  }

  if (error instanceof Error && error.message.includes("cancelled")) {
    return "Passkey verification was cancelled. No changes were made.";
  }

  return "Unable to deactivate your account. Please try again.";
}

interface AccountDeactivationPanelProps {
  onClose?: () => void;
}

export default function AccountDeactivationPanel({
  onClose,
}: AccountDeactivationPanelProps = {}) {
  const [password, setPassword] = useState("");
  const [passwordVisible, setPasswordVisible] = useState(false);
  const [code, setCode] = useState("");
  const [useRecoveryCode, setUseRecoveryCode] = useState(false);

  const [method, setMethod] =
    useState<VerificationMethod>("authenticator");

  const [confirmationOpen, setConfirmationOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  function requestConfirmation(selectedMethod: VerificationMethod) {
    setMethod(selectedMethod);
    setError("");
    setConfirmationOpen(true);
  }

  async function confirmDeactivation() {
    if (busy || !password.trim()) return;

    setBusy(true);
    setError("");

    try {
      const proof =
        method === "passkey"
          ? await accountPasskeyService.authenticateForDeactivation()
          : undefined;

      await accountDeactivationService.deactivate({
        password,
        code:
          method === "authenticator" && code.trim()
            ? code.trim()
            : undefined,
        useRecoveryCode:
          method === "authenticator" && useRecoveryCode,
        passkeyCeremonyId: proof?.ceremonyId,
        passkeyAssertion: proof?.assertionResponse,
        confirmDeactivation: true,
      });
    } catch (cause) {
      setConfirmationOpen(false);
      setError(getErrorMessage(cause));
    } finally {
      setBusy(false);
    }
  }

  const panelContent = (
    <section className={onClose ? "space-y-5" : "nf-surface space-y-5 border-l-4 border-red-500 p-5 sm:p-6"}>
      {!onClose && (
      <header className="flex items-center gap-3">
        <AlertTriangle size={23} className="text-red-500" />

        <div>
          <h2 className="nf-text-primary text-lg font-semibold">
            Deactivate account
          </h2>

          <p className="nf-text-muted text-sm">
            Permanently disable your account.
          </p>
        </div>
      </header>
      )}

      <div className="space-y-2">
        <p className="nf-text-secondary text-sm">
          Deactivating your account marks it inactive and revokes all
          active sessions. You will be signed out.
        </p>

        <p className="nf-text-secondary text-sm">
          You must transfer ownership of your workspaces before
          deactivation. Your account cannot be deactivated while
          you still own a workspace.
        </p>
      </div>

      {error && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {error}
        </p>
      )}

      <div className="space-y-2">
        <label
          htmlFor="deactivation-password"
          className="nf-text-primary block text-sm font-medium"
        >
          Confirm your password
        </label>

        <div className="relative">
        <input
          id="deactivation-password"
          type={passwordVisible ? "text" : "password"}
          autoComplete="current-password"
          value={password}
          onChange={(event) => setPassword(event.target.value)}
          maxLength={256}
          disabled={busy}
          className="nf-input w-full pr-12"
          placeholder="Enter your current password"
        />
          <button
            type="button"
            aria-label={passwordVisible ? "Hide password" : "Show password"}
            aria-controls="deactivation-password"
            disabled={busy}
            className="nf-focusable nf-text-muted absolute inset-y-0 right-0 flex items-center px-3"
            onClick={() => setPasswordVisible((current) => !current)}
          >
            {passwordVisible ? <EyeOff size={18} /> : <Eye size={18} />}
          </button>
        </div>
      </div>

      <div className="space-y-3">
        <label
          htmlFor="deactivation-code"
          className="nf-text-primary block text-sm font-medium"
        >
          Authenticator or recovery code
        </label>

        <input
          id="deactivation-code"
          type="text"
          autoComplete="one-time-code"
          value={code}
          onChange={(event) => setCode(event.target.value)}
          maxLength={64}
          disabled={busy}
          className="nf-input w-full"
          placeholder={
            useRecoveryCode
              ? "Enter a recovery code"
              : "Enter your six-digit code"
          }
        />

        <label className="flex items-center gap-2 nf-text-secondary text-sm">
          <input
            type="checkbox"
            checked={useRecoveryCode}
            disabled={busy}
            onChange={(event) => setUseRecoveryCode(event.target.checked)}
          />
          Use a recovery code instead
        </label>
      </div>

      <div className="flex flex-wrap gap-3">
        <Button
          variant="danger"
          disabled={busy || !password.trim()}
          onClick={() => requestConfirmation("authenticator")}
        >
          Continue with password / MFA
        </Button>

        {accountPasskeyService.isSupported() && (
          <Button
            variant="outline"
            disabled={busy || !password.trim()}
            onClick={() => requestConfirmation("passkey")}
          >
            Continue with passkey
          </Button>
        )}
      </div>

      <ConfirmDialog
        open={confirmationOpen}
        title="Confirm account deactivation"
        description="Your account will become inactive and all active sessions will be revoked. You will be signed out. Make sure you have transferred workspace ownership before continuing."
        confirmLabel="Deactivate account"
        loading={busy}
        onConfirm={() => void confirmDeactivation()}
        onCancel={() => {
          if (!busy) setConfirmationOpen(false);
        }}
      />
    </section>
  );

  if (!onClose) return panelContent;

  return (
    <Modal
      open
      size="md"
      title="Deactivate account"
      description="Verify your identity before continuing."
      disableClose={busy || confirmationOpen}
      onClose={onClose}
    >
      {panelContent}
    </Modal>
  );
}