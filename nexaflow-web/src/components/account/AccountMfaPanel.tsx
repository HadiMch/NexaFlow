import { useState } from "react";
import { ShieldCheck } from "lucide-react";

import Button from "../ui/Button";
import MfaEnrollmentForm from "./MfaEnrollmentForm";
import MfaManagementForm from "./MfaManagementForm";
import useAccountMfa from "../../hooks/useAccountMfa";

type PanelMode = "idle" | "enroll" | "disable" | "regenerate";

export default function AccountMfaPanel() {
  const [mode, setMode] = useState<PanelMode>("idle");

  const {
    status,
    enrollment,
    loading,
    busy,
    error,
    enroll,
    confirm,
    disable,
    regenerate,
    cancel,
  } = useAccountMfa();

  function closeForm() {
    cancel();
    setMode("idle");
  }

  return (
    <section className="nf-surface space-y-5 p-5 sm:p-6">
      <header className="flex items-center gap-3">
        <ShieldCheck size={22} className="text-indigo-500" />

        <div>
          <h2 className="nf-text-primary text-lg font-semibold">
            Two-factor authentication
          </h2>

          <p className="nf-text-muted text-sm">
            Use an authenticator app for six-digit verification and recovery-code protection. You can also register passkeys as an additional sign-in method.
          </p>
        </div>
      </header>

      {loading && (
        <p role="status" className="nf-text-muted text-sm">
          Loading security settings...
        </p>
      )}

      {error && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {error}
        </p>
      )}

      {status && (
        <>
          <p className="text-sm font-semibold">
            {status.enabled ? "Enabled" : "Not enabled"}
          </p>

          {status.enabled && (
            <p className="nf-text-secondary text-sm">
              Unused recovery codes: {status.remainingRecoveryCodes}
            </p>
          )}

          {!status.available ? (
            <p className="nf-text-muted text-sm">
              MFA management is currently unavailable.
            </p>
          ) : mode === "idle" ? (
            <div className="flex flex-wrap gap-3">
              {!status.enabled ? (
                <Button onClick={() => setMode("enroll")}>
                  Set up authenticator
                </Button>
              ) : (
                <>
                  <Button
                    variant="outline"
                    onClick={() => setMode("regenerate")}
                  >
                    Regenerate recovery codes
                  </Button>

                  <Button
                    variant="outline"
                    onClick={() => setMode("disable")}
                  >
                    Disable MFA
                  </Button>
                </>
              )}
            </div>
          ) : mode === "enroll" ? (
            <MfaEnrollmentForm
              enrollment={enrollment}
              busy={busy}
              onEnroll={enroll}
              onConfirm={confirm}
              onCancel={closeForm}
            />
          ) : (
            <MfaManagementForm
              key={mode}
              action={mode}
              busy={busy}
              onSubmit={mode === "disable" ? disable : regenerate}
              onCancel={closeForm}
            />
          )}
        </>
      )}
    </section>
  );
}
