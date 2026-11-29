import {
  ChevronLeft,
  ChevronRight,
  History,
  RefreshCw,
} from "lucide-react";

import Button from "../ui/Button";
import AccountSecurityActivityItem from "./AccountSecurityActivityItem";

import useAccountSecurityActivity from "../../hooks/useAccountSecurityActivity";

export default function AccountSecurityActivityPanel() {
  const {
    items,
    loading,
    loaded,
    error,
    page,
    hasMore,
    refresh,
    nextPage,
    previousPage,
  } = useAccountSecurityActivity();

  return (
    <section className="nf-surface space-y-5 p-5 sm:p-6">
      <header className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex items-start gap-3">
          <History
            size={22}
            className="shrink-0 text-indigo-500"
            aria-hidden="true"
          />

          <div>
            <h2 className="nf-text-primary text-lg font-semibold">
              Security activity
            </h2>

            <p className="nf-text-muted text-sm">
              Review recent security events for your account.
            </p>
          </div>
        </div>

        <Button
          variant="outline"
          icon={<RefreshCw size={16} />}
          onClick={refresh}
          disabled={loading}
        >
          Refresh activity
        </Button>
      </header>

      <p className="nf-text-muted text-xs">
        Device descriptions are approximate. Repeated failed sign-in
        attempts may be grouped by limiting how often they are recorded.
      </p>

      {error && (
        <p
          role="alert"
          className="text-sm text-red-600 dark:text-red-400"
        >
          {error}
        </p>
      )}

      {loading ? (
        <p role="status" className="nf-text-muted text-sm">
          Loading security activity...
        </p>
      ) : loaded && (
        items.length === 0 ? (
          <p className="nf-text-muted text-sm">
            No security activity found.
          </p>
        ) : (
          <ul className="space-y-3">
            {items.map((event) => (
              <AccountSecurityActivityItem
                key={event.id}
                event={event}
              />
            ))}
          </ul>
        )
      )}

      {(page > 1 || hasMore) && (
        <nav
          aria-label="Security activity pagination"
          className="flex flex-wrap items-center justify-between gap-3"
        >
          <Button
            variant="outline"
            size="sm"
            icon={<ChevronLeft size={16} />}
            disabled={loading || page <= 1}
            onClick={previousPage}
          >
            Previous
          </Button>

          <span className="nf-text-muted text-xs">
            Page {page}
          </span>

          <Button
            variant="outline"
            size="sm"
            icon={<ChevronRight size={16} />}
            disabled={loading || !hasMore}
            onClick={nextPage}
          >
            Next
          </Button>
        </nav>
      )}
    </section>
  );
}
