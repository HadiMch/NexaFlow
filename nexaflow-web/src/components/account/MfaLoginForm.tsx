import { useState, type FormEvent } from "react";
import { LoaderCircle, ShieldCheck } from "lucide-react";

import { normalizeMfaCode } from "../../utils/mfaValidation";

interface MfaLoginFormProps {
  submitting: boolean;
  disabled: boolean;
  remainingSeconds: number;
  error: string;
  onVerify: (
    code: string,
    useRecoveryCode: boolean,
  ) => Promise<void>;
  onCancel: () => void;
}

export default function MfaLoginForm({
  submitting,
  remainingSeconds,
  disabled,
  error,
  onVerify,
  onCancel,
}: MfaLoginFormProps) {
  const [code, setCode] = useState("");
  const [useRecoveryCode, setUseRecoveryCode] = useState(false);
  const [validationError, setValidationError] = useState("");

  const busy = submitting || disabled;

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (busy) {
      return;
    }

    const normalized = normalizeMfaCode(code, useRecoveryCode);

    if (!normalized) {
      setValidationError(
        useRecoveryCode
          ? "Enter a valid recovery code."
          : "Enter your six-digit authenticator code.",
      );

      return;
    }

    setValidationError("");
    setCode("");

    await onVerify(normalized, useRecoveryCode);
  }

  function changeMethod() {
    setCode("");
    setValidationError("");
    setUseRecoveryCode((previous) => !previous);
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-5">
      <div className="text-center">
        <ShieldCheck
          size={32}
          className="mx-auto mb-3"
          aria-hidden="true"
        />

        <h2 className="text-xl font-semibold">
          Two-step verification
        </h2>

        <p className="nf-text-muted mt-2 text-sm">
          {useRecoveryCode
            ? "Enter one of your unused recovery codes."
            : "Enter the code from your authenticator app."}
        </p>

        {disabled && remainingSeconds > 0 && (
          <div
            role="status"
            aria-live="polite"
            className="mt-4 rounded-xl border px-4 py-3 text-sm"
            style={{
              background: "var(--nf-warning-soft)",
              borderColor: "var(--nf-warning)",
              color: "var(--nf-warning)",
            }}
          >
            <p className="font-semibold">
              Sign-in temporarily locked
            </p>
            <p className="mt-1">
              Too many unsuccessful verification attempts.
              Please wait before trying again.
            </p>
            <p className="mt-2 font-bold tabular-nums">
              Time remaining:{" "}
              {String(Math.floor(remainingSeconds / 60)).padStart(2, "0")}:
              {String(remainingSeconds % 60).padStart(2, "0")}
            </p>
          </div>
        )}
      </div>

      <div>
        <label
          htmlFor="mfa-login-code"
          className="mb-2 block text-sm font-medium"
        >
          {useRecoveryCode ? "Recovery code" : "Authenticator code"}
        </label>

        <input
          id="mfa-login-code"
          type="text"
          inputMode={useRecoveryCode ? "text" : "numeric"}
          autoComplete={useRecoveryCode ? "off" : "one-time-code"}
          autoCapitalize="none"
          spellCheck={false}
          maxLength={useRecoveryCode ? 64 : 6}
          value={code}
          onChange={(event) => {
            setCode(event.target.value);
            setValidationError("");
          }}
          disabled={busy}
          required
          className="nf-focusable w-full rounded-xl border px-4 py-3 text-sm"
          style={{
            background: "var(--nf-background)",
            borderColor: "var(--nf-border)",
            color: "var(--nf-text)",
          }}
        />
      </div>

      {(validationError || error) && (
        <div
          role="alert"
          className="rounded-xl border px-4 py-3 text-sm"
          style={{
            background: "var(--nf-danger-soft)",
            borderColor: "var(--nf-danger)",
            color: "var(--nf-danger)",
          }}
        >
          {validationError || error}
        </div>
      )}

      <button
        type="submit"
        disabled={busy}
        className="nf-button-primary nf-focusable flex w-full items-center justify-center gap-2 rounded-xl px-5 py-3 text-sm font-semibold disabled:opacity-60"
      >
        {submitting && (
          <LoaderCircle
            size={18}
            className="animate-spin"
            aria-hidden="true"
          />
        )}

        {submitting ? "Verifying..." : "Verify and sign in"}
      </button>

      <button
        type="button"
        disabled={busy}
        onClick={changeMethod}
        className="nf-focusable block w-full text-center text-sm font-semibold hover:underline"
        style={{ color: "var(--nf-primary-text)" }}
      >
        {useRecoveryCode
          ? "Use authenticator app"
          : "Use a recovery code"}
      </button>

      <button
        type="button"
        disabled={busy}
        onClick={onCancel}
        className="nf-focusable nf-text-muted block w-full text-center text-sm"
      >
        Back to sign in
      </button>
    </form>
  );
}
