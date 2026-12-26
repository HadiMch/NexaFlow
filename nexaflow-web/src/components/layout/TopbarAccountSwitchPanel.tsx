import { useEffect, useRef, useState } from "react";
import { ArrowLeft, UserRound, ChevronRight } from "lucide-react";

import { useAuth } from "../../context/AuthContext";
import useRememberedAccounts from "../../hooks/useRememberedAccounts";

interface TopbarAccountSwitchPanelProps {
  onBack: () => void;
  onComplete: () => void;
}

export default function TopbarAccountSwitchPanel({
  onBack,
  onComplete,
}: TopbarAccountSwitchPanelProps) {
  const { user, restoreRememberedSession } = useAuth();

  const {
    accounts,
    loading,
    loaded,
    error,
    load,
  } = useRememberedAccounts();

  const [switching, setSwitching] = useState(false);
  const [switchError, setSwitchError] = useState(false);
  const pending = useRef(false);
  const backRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    backRef.current?.focus();
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const availableAccounts = accounts.filter(
    (account) => account.sessionId !== user?.sessionId,
  );

  async function selectAccount(sessionId: string) {
    if (pending.current || !restoreRememberedSession) return;

    if (!availableAccounts.some(
      (account) => account.sessionId === sessionId,
    )) return;

    pending.current = true;
    setSwitching(true);
    setSwitchError(false);

    try {
      await restoreRememberedSession(sessionId);
      onComplete();
    } catch {
      setSwitchError(true);
    } finally {
      pending.current = false;
      setSwitching(false);
    }
  }

  return (
    <section
      aria-label="Switch account"
      className="nf-account-switch-panel"
      aria-busy={loading || switching}
    >
      <button
        type="button"
        ref={backRef}
        className="nf-account-switch-back"
        onClick={onBack}
        disabled={switching}
      >
        <ArrowLeft size={15} aria-hidden="true" />
        <span>Switch account</span>
      </button>

      {loading && (
        <p role="status">Loading accounts...</p>
      )}

      {loaded && availableAccounts.length === 0 && (
        <p>No other remembered accounts.</p>
      )}

      {availableAccounts.map((account) => (
        <button
          key={account.sessionId}
          type="button"
          className="nf-account-switch-option"
          disabled={switching || !restoreRememberedSession}
          onClick={() => void selectAccount(account.sessionId)}
        >
          <UserRound size={17} aria-hidden="true" />
          <span>{account.email}</span>
          <ChevronRight size={14} aria-hidden="true" />
        </button>
      ))}

      {switching && (
        <p role="status">Switching account...</p>
      )}

      {error && (
        <div role="alert">
          <p>Unable to load accounts.</p>
          <button
            type="button"
            onClick={() => void load()}
          >
            Try again
          </button>
        </div>
      )}

      {switchError && (
        <p role="alert">
          Unable to switch account. Please try again.
        </p>
      )}
    </section>
  );
}
