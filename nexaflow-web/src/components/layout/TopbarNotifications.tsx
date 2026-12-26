import { useEffect, useId, useRef, useState } from "react";
import { Bell, Mail, ShieldCheck, RefreshCw } from "lucide-react";
import { Link } from "react-router";

import useWorkspaceIncomingRequests from "../../hooks/useWorkspaceIncomingRequests";

interface Props {
  sessionKey: string;
}

export default function TopbarNotifications({
  sessionKey,
}: Props) {
  const [open, setOpen] = useState(false);

  const root = useRef<HTMLDivElement>(null);
  const trigger = useRef<HTMLButtonElement>(null);
  const panelId = useId();

  const { requests, loading, error, refresh } =
    useWorkspaceIncomingRequests(sessionKey);

  useEffect(() => {
    if (!open) return;

    function handlePointer(event: PointerEvent) {
      if (
        event.target instanceof Node &&
        !root.current?.contains(event.target)
      ) {
        setOpen(false);
      }
    }

    function handleKey(event: KeyboardEvent) {
      if (event.key === "Escape") {
        setOpen(false);
        trigger.current?.focus();
      }
    }

    document.addEventListener("pointerdown", handlePointer);
    document.addEventListener("keydown", handleKey);

    return () => {
      document.removeEventListener("pointerdown", handlePointer);
      document.removeEventListener("keydown", handleKey);
    };
  }, [open]);

  if (!sessionKey) return null;

  return (
    <div
      ref={root}
      className="nf-topbar-notifications"
      onBlur={(event) => {
        if (
          event.relatedTarget instanceof Node &&
          !event.currentTarget.contains(event.relatedTarget)
        ) {
          setOpen(false);
        }
      }}
    >
      <button
        ref={trigger}
        type="button"
        className="nf-topbar-icon nf-focusable nf-notification-trigger"
        aria-label={`Notifications, ${requests.length} pending requests`}
        aria-expanded={open}
        aria-controls={panelId}
        onClick={() => {
          if (!open) refresh();
          setOpen(!open);
        }}
      >
        <Bell size={21} aria-hidden="true" />

        {requests.length > 0 && (
          <span className="nf-notification-count" aria-hidden="true">
            {requests.length === 50 ? "50+" : requests.length}
          </span>
        )}
      </button>

      {open && (
        <section
          id={panelId}
          className="nf-topbar-dropdown nf-notification-panel"
          aria-label="Workspace notifications"
        >
          <div className="nf-notification-header">
            <strong>Notifications</strong>

            <button
              type="button"
              className="nf-topbar-icon nf-focusable"
              aria-label="Refresh notifications"
              onClick={refresh}
            >
              <RefreshCw size={16} aria-hidden="true" />
            </button>
          </div>

          {loading ? (
            <p role="status">Loading notifications...</p>
          ) : error ? (
            <p role="alert">Unable to load notifications.</p>
          ) : requests.length === 0 ? (
            <p className="nf-text-muted text-sm">
              No pending workspace requests.
            </p>
          ) : (
            <ul className="nf-notification-list">
              {requests.map((request) => (
                <li key={`${request.type}:${request.id}`}>
                  <div className="nf-notification-item">
                    {request.type === "Invitation" ? (
                      <Mail size={19} aria-hidden="true" />
                    ) : (
                      <ShieldCheck size={19} aria-hidden="true" />
                    )}

                    <div className="min-w-0">
                      <p className="nf-text-primary font-semibold text-sm">
                        {request.type === "Invitation"
                          ? "Workspace invitation"
                          : "Ownership transfer request"}
                      </p>

                      <p className="nf-text-primary break-words text-sm">
                        {request.workspaceName}
                      </p>

                      {request.type === "Invitation" ? (
                        <p className="nf-text-muted text-xs">
                          Check your email or spam folder for
                          the secure invitation link.
                        </p>
                      ) : (
                        <Link
                          className="nf-focusable text-sm underline"
                          to={`/workspaces?workspace=${encodeURIComponent(request.workspaceId)}&transferWorkspace=${encodeURIComponent(request.workspaceId)}`}
                          onClick={() => setOpen(false)}
                        >
                          Review ownership transfer
                        </Link>
                      )}

                      <p className="nf-text-muted text-xs">
                        Expires: {new Date(request.expiresAt).toLocaleString()}
                      </p>
                    </div>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>
      )}
    </div>
  );
}