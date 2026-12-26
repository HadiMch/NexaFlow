import { useState } from "react";
import { AlertTriangle } from "lucide-react";

import Button from "../ui/Button";
import AccountDeactivationPanel from "./AccountDeactivationPanel";

export default function AccountDangerZone() {
  const [open, setOpen] = useState(false);

  return (
    <section className="nf-surface space-y-5 border border-red-500/30 p-5 sm:p-6">
      <header className="flex items-center gap-3">
        <AlertTriangle
          size={22}
          className="text-red-500"
          aria-hidden="true"
        />

        <h2 className="text-lg font-semibold text-red-600 dark:text-red-400">
          Danger zone
        </h2>
      </header>

      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div className="min-w-0 space-y-1">
          <h3 className="nf-text-primary text-sm font-semibold">
            Deactivate account
          </h3>

          <p className="nf-text-muted text-sm">
            Permanently disable your account and revoke all active sessions.
          </p>
        </div>

        <Button
          type="button"
          variant="danger"
          onClick={() => setOpen(true)}
        >
          Deactivate account
        </Button>
      </div>

      {open && (
        <AccountDeactivationPanel
          onClose={() => setOpen(false)}
        />
      )}
    </section>
  );
}
