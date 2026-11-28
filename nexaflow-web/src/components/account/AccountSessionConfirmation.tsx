import { TriangleAlert } from "lucide-react";

import Button from "../ui/Button";

import type { SessionAction } from "../../hooks/useAccountSessions";

interface AccountSessionConfirmationProps {
  action: SessionAction;
  saving: boolean;
  onCancel: () => void;
  onConfirm: () => void;
}

export default function AccountSessionConfirmation({
  action,
  saving,
  onCancel,
  onConfirm,
}: AccountSessionConfirmationProps) {
  const isCurrent =
    action.type === "single" && action.session.isCurrent;

  const message =
    action.type === "others"
      ? "All other sessions will be signed out. Your current session will remain active."
      : isCurrent
        ? "You will be signed out of your current session."
        : "The selected session will lose access to your account.";

  return (
    <section
      aria-label="Confirm session revocation"
      className="space-y-4 rounded-xl border border-amber-500/30 bg-amber-500/10 p-4"
    >
      <div className="flex items-start gap-3">
        <TriangleAlert
          size={20}
          className="shrink-0 text-amber-500"
          aria-hidden="true"
        />

        <div className="space-y-1">
          <h3 className="nf-text-primary font-semibold">
            Confirm session revocation
          </h3>

          <p className="nf-text-secondary text-sm">{message}</p>
        </div>
      </div>

      <div className="flex flex-wrap justify-end gap-3">
        <Button
          type="button"
          variant="outline"
          disabled={saving}
          onClick={onCancel}
        >
          Cancel
        </Button>

        <Button
          type="button"
          disabled={saving}
          loading={saving}
          onClick={onConfirm}
        >
          Confirm sign out
        </Button>
      </div>
    </section>
  );
}
