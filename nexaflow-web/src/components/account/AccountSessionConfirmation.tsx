import { TriangleAlert } from "lucide-react";

import Button from "../ui/Button";
import Modal from "../ui/Modal";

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
    <Modal
      open
      size="md"
      title="Confirm session revocation"
      disableClose={saving}
      onClose={onCancel}
    >
      <div className="space-y-5">
        <div className="nf-security-warning flex items-start gap-3">
          <TriangleAlert
            size={22}
            className="shrink-0 text-amber-500"
            aria-hidden="true"
          />

          <p className="nf-text-secondary text-sm">
            {message}
          </p>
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

          <Button variant="danger"
            type="button"
            disabled={saving}
            loading={saving}
            onClick={onConfirm}
          >
            Confirm sign out
          </Button>
        </div>
      </div>
    </Modal>
  );
}
