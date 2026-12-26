import { localCalendarDate, shiftCalendarDate } from "../../utils/securityActivityDate";
import { useEffect, useState } from "react";

import {
  ChevronLeft,
  ChevronRight,
  History,
  RefreshCw,
} from "lucide-react";

import Button from "../ui/Button";
import Modal from "../ui/Modal";
import AccountSecurityActivityItem from "./AccountSecurityActivityItem";

import useAccountSecurityActivity from "../../hooks/useAccountSecurityActivity";

export default function AccountSecurityActivityPanel() {
  const [historyOpen, setHistoryOpen] = useState(false);

  const {
    items,
    date,
    selectDate,
    loading,
    loaded,
    error,
    page,
    hasMore,
    refresh,
    nextPage,
    previousPage,
  } = useAccountSecurityActivity();

  useEffect(() => {
    if (historyOpen) return;

    const checkDate = () => {
      if (date !== localCalendarDate()) {
        selectDate(localCalendarDate());
      }
    };

    checkDate();

    const timer = window.setInterval(checkDate, 15000);

    window.addEventListener("focus", checkDate);
    document.addEventListener("visibilitychange", checkDate);

    return () => {
      window.clearInterval(timer);
      window.removeEventListener("focus", checkDate);
      document.removeEventListener("visibilitychange", checkDate);
    };
  }, [date, historyOpen, selectDate]);

  function refreshToday() {
    selectDate(localCalendarDate());
    refresh();
  }

  function closeHistory() {
    setHistoryOpen(false);

    selectDate(localCalendarDate());
    refresh();
  }

  function renderEvents(limit?: number) {
    if (loading) {
      return (
        <p role="status" className="nf-text-muted text-sm">
          Loading security activity...
        </p>
      );
    }

    if (error) {
      return (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {error}
        </p>
      );
    }

    if (!loaded) return null;

    if (items.length === 0) {
      return (
        <p className="nf-text-muted text-sm">
          No security activity recorded for this date.
        </p>
      );
    }

    return (
      <ul className="space-y-2">
        {(limit === undefined ? items : items.slice(0, limit)).map((event) => (
          <AccountSecurityActivityItem
            key={event.id}
            event={event}
          />
        ))}
      </ul>
    );
  }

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
              Review today's security events for your account.
            </p>
          </div>
        </div>

        {!historyOpen && (<Button
          variant="outline"
          icon={<RefreshCw size={16} />}
          onClick={refreshToday}
          disabled={loading || historyOpen}
        >
          Refresh activity
        </Button>)}
      </header>

      {!historyOpen && renderEvents(5)}

      <div className="flex flex-wrap items-center justify-between gap-3">
        <p className="nf-text-muted text-xs">
          Showing up to five of today's security events.
        </p>

        <Button
          variant="outline"
          disabled={loading || historyOpen}
          onClick={() => {
            selectDate(localCalendarDate());
            setHistoryOpen(true);
          }}
        >
          View all activity
        </Button>
      </div>

      {historyOpen && (
        <Modal
          open
          size="lg"
          title="Security activity history"
          description="Select a date to review your recorded security events."
          onClose={closeHistory}
        >
          <div className="nf-security-dialog-content space-y-5">
            <p className="nf-text-muted text-xs">
              Device descriptions are approximate. Repeated failed sign-in
              attempts may be grouped by limiting how often they are recorded.
            </p>

            <div className="flex justify-end">
              <Button
                variant="outline"
                icon={<RefreshCw size={16} />}
                disabled={loading}
                onClick={refresh}
              >
                Refresh activity
              </Button>
            </div>

            <div className="nf-security-date-filter">
              <label
                htmlFor="security-activity-date"
                className="nf-text-primary text-sm font-semibold"
              >
                Activity date
              </label>

              <div className="flex flex-wrap items-center gap-2">
                <Button
                  variant="outline"
                  aria-label="Previous date"
                  onClick={() => selectDate(shiftCalendarDate(date, -1))}
                  icon={<ChevronLeft size={16} />}
                />

                <input
                  id="security-activity-date"
                  type="date"
                  className="nf-input min-w-0 flex-1"
                  value={date}
                  max={localCalendarDate()}
                  onChange={(event) => selectDate(event.target.value)}
                />

                <Button
                  variant="outline"
                  aria-label="Next date"
                  disabled={date >= localCalendarDate()}
                  onClick={() => selectDate(shiftCalendarDate(date, 1))}
                  icon={<ChevronRight size={16} />}
                />

                <Button
                  variant="outline"
                  onClick={() => selectDate(localCalendarDate())}
                >
                  Today
                </Button>
              </div>

              <p className="nf-text-muted text-xs">
                Dates use your local timezone. Security activity is retained
                for up to 90 days.
              </p>
            </div>

            <p className="nf-text-secondary text-sm font-semibold">
              Activity for {new Date(`${date}T12:00:00`).toLocaleDateString(
                undefined,
                { dateStyle: "full" },
              )}
            </p>

            {renderEvents()}

            {(loaded || loading) && (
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

                <span aria-live="polite" aria-atomic="true" className="nf-text-muted text-xs">
                  Page {page}
                </span>

                <Button
                  variant="outline"
                  size="sm"
                  icon={<ChevronRight size={16} />}
                  disabled={loading || !hasMore || page >= 100}
                  onClick={nextPage}
                >
                  Next
                </Button>
              </nav>
            )}
            <div className="nf-security-dialog-actions">
              <Button
                type="button"
                variant="outline"
                onClick={closeHistory}
              >
                Close
              </Button>
            </div>
          </div>
        </Modal>
      )}
    </section>
  );
}
