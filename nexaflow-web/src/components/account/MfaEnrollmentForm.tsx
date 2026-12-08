import { QRCodeSVG } from "qrcode.react";
import { useState, type FormEvent } from "react";

import type { MfaEnrollment } from "../../services/mfaTypes";
import { normalizeAuthenticatorCode } from "../../utils/mfaValidation";
import Input from "../ui/Input";
import Button from "../ui/Button";

interface MfaEnrollmentFormProps {
  enrollment: MfaEnrollment | null;
  busy: boolean;
  onEnroll: (password: string) => Promise<void>;
  onConfirm: (code: string) => Promise<void>;
  onCancel: () => void;
}

export default function MfaEnrollmentForm({
  enrollment,
  busy,
  onEnroll,
  onConfirm,
  onCancel,
}: MfaEnrollmentFormProps) {
  const [password, setPassword] = useState("");
  const [code, setCode] = useState("");

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (busy) return;

    if (!enrollment) {
      if (!password) return;

      const submitted = password;

      setPassword("");

      await onEnroll(submitted);
      return;
    }

    const normalized = normalizeAuthenticatorCode(code);

    if (!normalized) return;

    setCode("");

    await onConfirm(normalized);
  }

  return (
    <form onSubmit={submit} className="space-y-4">
      {!enrollment ? (
        <Input
          label="Current password"
          name="mfaEnrollmentPassword"
          type="password"
          autoComplete="current-password"
          maxLength={256}
          value={password}
          onChange={(event) => setPassword(event.target.value)}
          disabled={busy}
          required
        />
      ) : (
        <>
          <div className="space-y-4">
            <div className="space-y-2">
              <h3 className="nf-text-primary font-semibold">
                Set up your authenticator app
              </h3>
              <p className="nf-text-secondary text-sm">
                Scan this QR code using Google Authenticator,
                Microsoft Authenticator, or another compatible app.
              </p>
            </div>

            <div className="flex justify-center rounded-xl border bg-white p-5">
              <QRCodeSVG
                value={enrollment.enrollmentUri}
                size={216}
                level="M"
                includeMargin
                title="NexaFlow authenticator enrollment QR code"
              />
            </div>

            <ol className="nf-text-secondary list-inside list-decimal space-y-2 text-sm">
              <li>Open your authenticator application.</li>
              <li>Choose the option to add an account using a QR code.</li>
              <li>Scan the code above and enter the six-digit code below.</li>
            </ol>

            <details className="rounded-xl border p-4">
              <summary className="cursor-pointer text-sm font-semibold">
                Can't scan the QR code? Enter the setup key manually.
              </summary>

              <div className="mt-3 space-y-2">
                <p className="nf-text-muted text-xs">
                  Enter this key into your authenticator application.
                </p>
                <code className="block break-all text-sm">
                  {enrollment.key}
                </code>
              </div>
            </details>

            <p className="nf-text-muted text-xs">
              Keep your QR code and setup key private. Setup expires at{" "}
              {new Date(enrollment.expiresAt).toLocaleTimeString()}.
            </p>
          </div>

          <Input
            label="Authenticator code"
            name="mfaEnrollmentCode"
            type="text"
            inputMode="numeric"
            autoComplete="one-time-code"
            maxLength={6}
            value={code}
            onChange={(event) => setCode(event.target.value)}
            disabled={busy}
            required
          />
        </>
      )}

      <div className="flex flex-wrap justify-end gap-3">
        <Button
          type="button"
          variant="outline"
          disabled={busy}
          onClick={onCancel}
        >
          Cancel
        </Button>

        <Button
          type="submit"
          loading={busy}
          disabled={
            enrollment
              ? normalizeAuthenticatorCode(code) === null
              : !password
          }
        >
          {enrollment ? "Enable two-factor authentication" : "Continue"}
        </Button>
      </div>
    </form>
  );
}
