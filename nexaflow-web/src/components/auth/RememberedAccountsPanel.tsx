import { UserRound, ChevronRight } from "lucide-react";
import type { RememberedAccountSession } from "../../services/authService";

interface RememberedAccountsPanelProps {
  accounts: RememberedAccountSession[];
  disabled?: boolean;
  onSelect: (sessionId: string) => void;
}

export default function RememberedAccountsPanel({
  accounts,
  disabled = false,
  onSelect,
}: RememberedAccountsPanelProps) {
  if (accounts.length === 0) return null;

  return (
    <section
      aria-label="Remembered accounts"
      className="space-y-3"
    >
      <h2 className="text-sm font-semibold text-[var(--nf-text)]">
        Continue with a remembered account
      </h2>

      {accounts.map((account) => (
        <button
          key={account.sessionId}
          type="button"
          disabled={disabled}
          onClick={() => onSelect(account.sessionId)}
          className="flex w-full items-center gap-3 rounded-lg
            border border-[var(--nf-border)] bg-[var(--nf-surface)]
            p-3 text-left text-[var(--nf-text)]
            transition-colors hover:bg-[var(--nf-primary-soft)]
            focus-visible:outline focus-visible:outline-2
            disabled:cursor-not-allowed disabled:opacity-50"
        >
          <span
            className="flex h-9 w-9 shrink-0 items-center
              justify-center rounded-full bg-[var(--nf-primary-soft)]
              text-[var(--nf-primary-text)]"
          >
            <UserRound size={18} aria-hidden="true" />
          </span>

          <span className="min-w-0 flex-1 break-all text-sm font-medium">
            {account.email}
          </span>

          <ChevronRight
            size={18}
            className="shrink-0"
            aria-hidden="true"
          />
        </button>
      ))}
    </section>
  );
}
