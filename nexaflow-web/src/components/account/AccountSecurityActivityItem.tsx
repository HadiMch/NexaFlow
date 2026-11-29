import {
  ShieldCheck,
  TriangleAlert,
} from "lucide-react";

import type {
  AccountSecurityEvent,
} from "../../types/accountSecurityActivity";

import {
  describeSecurityEvent,
} from "../../utils/securityEventPresentation";

import {
  describeSessionDevice,
  formatSessionDate,
} from "../../utils/sessionDevice";

interface Props {
  event: AccountSecurityEvent;
}

export default function AccountSecurityActivityItem({
  event,
}: Props) {
  const presentation = describeSecurityEvent(event.type);

  const device = event.userAgent
    ? describeSessionDevice(event.userAgent)
    : null;

  const Icon = presentation.warning
    ? TriangleAlert
    : ShieldCheck;

  return (
    <li className="nf-surface rounded-xl border border-slate-200 p-4 dark:border-slate-700">
      <div className="flex items-start gap-3">
        <Icon
          size={20}
          aria-hidden="true"
          className={
            presentation.warning
              ? "shrink-0 text-amber-500"
              : "shrink-0 text-indigo-500"
          }
        />

        <div className="min-w-0 flex-1 space-y-1">
          <h3 className="nf-text-primary text-sm font-semibold">
            {presentation.label}
          </h3>

          <p className="nf-text-secondary text-sm">
            {presentation.description}
          </p>

          {device && (
            <p className="nf-text-muted text-xs">
              {device.browser} · {device.platform}
            </p>
          )}

          {event.type === "OtherSessionsRevoked" &&
            event.affectedSessionCount !== null && (
              <p className="nf-text-muted text-xs">
                Sessions revoked: {event.affectedSessionCount}
              </p>
            )}

          <p className="nf-text-muted text-xs">
            {formatSessionDate(event.occurredAt)}
          </p>
        </div>
      </div>
    </li>
  );
}
