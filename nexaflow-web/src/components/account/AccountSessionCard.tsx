import { Monitor, Smartphone } from "lucide-react";

import Button from "../ui/Button";
import type { AccountSession } from "../../types/accountSession";

import {
  describeSessionDevice,
  formatSessionDate,
} from "../../utils/sessionDevice";

interface AccountSessionCardProps {
  session: AccountSession;
  disabled: boolean;
  onRevoke: (session: AccountSession) => void;
}

export default function AccountSessionCard({
  session,
  disabled,
  onRevoke,
}: AccountSessionCardProps) {
  const device = describeSessionDevice(session.userAgent);
  const DeviceIcon = device.mobile ? Smartphone : Monitor;

  return (
    <article className="nf-security-session-card">
      <div className="nf-security-row">
        <div className="nf-security-device-icon">
          <DeviceIcon size={24} aria-hidden="true" />
        </div>

        <div className="nf-security-row-content space-y-2">
          <div className="flex flex-wrap items-center gap-2">
            <h3 className="nf-text-primary font-semibold">
              {device.browser} · {device.platform}
            </h3>

            {session.isCurrent && (
              <span className="nf-security-status-enabled">
                Current session
              </span>
            )}
          </div>

          <p className="nf-text-muted text-xs">
            Last active: {formatSessionDate(session.lastSeenAt)}
          </p>

          <details className="nf-security-session-details">
            <summary className="nf-text-secondary cursor-pointer text-xs">
              Session details
            </summary>

            <div className="mt-3 space-y-2">
              <p className="nf-text-muted text-xs">
                Signed in: {formatSessionDate(session.createdAt)}
              </p>

              <p className="nf-text-muted text-xs">
                Expires: {formatSessionDate(session.expiresAt)}
              </p>
            </div>
          </details>
        </div>

        <div className="nf-security-actions">
          <Button className="nf-security-danger"
            type="button"
            variant="outline"
            disabled={disabled}
            onClick={() => onRevoke(session)}
          >
            {session.isCurrent ? "Sign out" : "Revoke session"}
          </Button>
        </div>
      </div>
    </article>
  );
}
