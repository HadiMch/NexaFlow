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
    <article className="space-y-4 rounded-xl border border-gray-200 p-4 dark:border-gray-700">
      <div className="flex flex-wrap items-start gap-3">
        <DeviceIcon
          size={24}
          className="nf-text-muted shrink-0"
          aria-hidden="true"
        />

        <div className="min-w-0 flex-1 space-y-1">
          <h3 className="nf-text-primary font-semibold">
            {device.browser} · {device.platform}
          </h3>

          {session.isCurrent && (
            <span className="text-xs font-semibold text-emerald-600 dark:text-emerald-400">
              Current session
            </span>
          )}

          <p className="nf-text-muted text-xs">
            Signed in: {formatSessionDate(session.createdAt)}
          </p>

          <p className="nf-text-muted text-xs">
            Last active: {formatSessionDate(session.lastSeenAt)}
          </p>

          <p className="nf-text-muted text-xs">
            Expires: {formatSessionDate(session.expiresAt)}
          </p>
        </div>
      </div>

      <div className="flex justify-end">
        <Button
          type="button"
          variant="outline"
          disabled={disabled}
          onClick={() => onRevoke(session)}
        >
          {session.isCurrent ? "Sign out" : "Revoke session"}
        </Button>
      </div>
    </article>
  );
}
