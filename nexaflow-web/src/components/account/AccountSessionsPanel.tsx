import { useEffect } from "react";
import { RefreshCw, ShieldCheck } from "lucide-react";

import Button from "../ui/Button";
import AccountSessionCard from "./AccountSessionCard";
import AccountSessionConfirmation from "./AccountSessionConfirmation";

import useAccountSessions from "../../hooks/useAccountSessions";

interface AccountSessionsPanelProps {
  onCountChange?: (count: number | null) => void;
}

export default function AccountSessionsPanel({
  onCountChange,
}: AccountSessionsPanelProps = {}) {
  const {
    sessions,
    loading,
    loaded,
    saving,
    error,
    success,
    action,
    reload,
    requestAction,
    cancelAction,
    confirmAction,
  } = useAccountSessions();

  useEffect(() => {
    onCountChange?.(
      loading || !loaded || error ? null : sessions.length,
    );
  }, [loading, loaded, error, sessions.length, onCountChange]);

  const hasOtherSessions = sessions.some(
    (session) => !session.isCurrent,
  );

  const disabled = loading || saving || action !== null;

  return (
    <section className="nf-surface space-y-6 p-5 sm:p-6">
      <header className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex items-start gap-3">
          <ShieldCheck
            size={22}
            className="shrink-0 text-indigo-500"
            aria-hidden="true"
          />

          <div>
            <h2 className="nf-text-primary text-lg font-semibold">
              Sessions &amp; Devices
            </h2>

            <p className="nf-text-muted text-sm">
              Manage your active authentication sessions.
            </p>
          </div>
        </div>

        <Button
          type="button"
          variant="outline"
          icon={<RefreshCw size={16} />}
          disabled={disabled}
          onClick={() => void reload()}
        >
          Refresh sessions
        </Button>
      </header>

      <p className="nf-text-muted text-xs">
        Device descriptions are approximate. Multiple sessions may
        belong to the same device.
      </p>

      {error && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {error}
        </p>
      )}

      {success && (
        <p role="status" className="text-sm text-emerald-600 dark:text-emerald-400">
          {success}
        </p>
      )}

      {loading ? (
        <p role="status" className="nf-text-muted text-sm">
          Loading your sessions...
        </p>
      ) : loaded ? (
        sessions.length === 0 ? (
          <p className="nf-text-muted text-sm">
            No active sessions found.
          </p>
        ) : (
          <div className="space-y-3">
            {sessions.map((session) => (
              <AccountSessionCard
                key={session.id}
                session={session}
                disabled={disabled}
                onRevoke={(selected) =>
                  requestAction({
                    type: "single",
                    session: selected,
                  })
                }
              />
            ))}
          </div>
        )
      ) : null}

      {loaded && hasOtherSessions && (
        <div className="flex justify-end">
          <Button
            type="button"
            variant="outline" className="nf-security-danger"
            disabled={disabled}
            onClick={() => requestAction({ type: "others" })}
          >
            Sign out all other sessions
          </Button>
        </div>
      )}

      {action && (
        <AccountSessionConfirmation
          action={action}
          saving={saving}
          onCancel={cancelAction}
          onConfirm={() => void confirmAction()}
        />
      )}
    </section>
  );
}
