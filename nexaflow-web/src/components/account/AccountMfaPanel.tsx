import Modal from "../ui/Modal";
import { useEffect, useState } from "react";
import { ShieldCheck } from "lucide-react";

import Button from "../ui/Button";
import MfaEnrollmentForm from "./MfaEnrollmentForm";
import MfaManagementForm from "./MfaManagementForm";
import useAccountMfa from "../../hooks/useAccountMfa";

type PanelMode = "idle" | "enroll" | "disable" | "regenerate";

interface AccountMfaPanelProps {
  onStatusChange?: (enabled: boolean | null) => void;
}

export default function AccountMfaPanel({
  onStatusChange,
}: AccountMfaPanelProps = {}) {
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

  useEffect(() => {
    onStatusChange?.(
      loading ? null : status?.enabled ?? null,
    );
  }, [loading, status, onStatusChange]);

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

      {error && mode === "idle" && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {error}
        </p>
      )}

      {status && (
        <>
          <div className="nf-security-status-box">
            <div className="flex min-w-0 flex-1 items-center gap-3">
              <ShieldCheck
                size={26}
                aria-hidden="true"
                className={status.enabled
                  ? "shrink-0 text-emerald-500"
                  : "shrink-0 text-amber-500"}
              />

              <div className="min-w-0 space-y-1">
                <p className="nf-text-primary font-semibold">
                  Authenticator app
                </p>

                <p className="nf-text-muted text-sm">
                  {status.enabled
                    ? "Additional sign-in verification is active."
                    : "Add another layer of protection to your account."}
                </p>
              </div>
            </div>

            <span className={status.enabled
              ? "nf-security-status-enabled"
              : "nf-security-status-disabled"}
            >
              {status.enabled ? "Enabled" : "Not enabled"}
            </span>
          </div>

          {status.enabled && (
            <div className="nf-security-status-box">
              <div>
                <p className="nf-text-primary font-semibold">
                  Recovery codes
                </p>

                <p className="nf-text-muted text-sm">
                  Unused recovery codes: {status.remainingRecoveryCodes}
                </p>
              </div>
            </div>
          )}

          {!status.available ? (
            <p className="nf-text-muted text-sm">
              MFA management is currently unavailable.
            </p>
          ) : (
            <div className="nf-security-actions">
              {!status.enabled ? (
                <Button
                  disabled={busy || mode !== "idle"}
                  onClick={() => setMode("enroll")}
                >
                  Set up authenticator
                </Button>
              ) : (
                <>
                  <Button
                    variant="outline"
                    disabled={busy || mode !== "idle"}
                    onClick={() => setMode("regenerate")}
                  >
                    Regenerate recovery codes
                  </Button>

                  <Button
                    variant="outline"
                    disabled={busy || mode !== "idle"}
                    onClick={() => setMode("disable")}
                  >
                    Disable MFA
                  </Button>
                </>
              )}
            </div>
          )}

          {mode !== "idle" && (
            <Modal
              open
              size="md"
              title={
                mode === "enroll"
                  ? "Set up authenticator"
                  : mode === "disable"
                    ? "Disable two-factor authentication"
                    : "Regenerate recovery codes"
              }
              disableClose={busy}
              onClose={closeForm}
            >
              <div className="space-y-4">
                {error && (
                  <p role="alert" className="text-sm text-red-500">
                    {error}
                  </p>
                )}

                {mode === "enroll" ? (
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
              </div>
            </Modal>
          )}
        </>
      )}
    </section>
  );
}
