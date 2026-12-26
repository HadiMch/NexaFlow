import { useState } from "react";

import Button from "../ui/Button";

import type {
  WorkspaceOwnershipTransfer,
} from "../../types/workspaceOwnershipTransfer";

interface Props {
  transfer: WorkspaceOwnershipTransfer;
  recipientEmail?: string;
  submitting: boolean;
  onCancel: () => Promise<boolean>;
}

export default function WorkspacePendingOwnershipTransfer({
  transfer,
  recipientEmail,
  submitting,
  onCancel,
}: Props) {
  const [confirming, setConfirming] = useState(false);

  const expiresAt = new Date(transfer.expiresAt);

  const expired = transfer.isExpired;

  return (
    <div className="workspace-transfer-pending space-y-3">
      <p className="nf-text-primary text-sm font-semibold">
        {expired
          ? "Ownership transfer expired"
          : "Ownership transfer awaiting acceptance"}
      </p>

      <p className="nf-text-secondary break-all text-sm">
        Recipient: {recipientEmail ?? transfer.recipientEmail ?? "Recipient unavailable"}
      </p>

      <p className="nf-text-muted text-xs">
        Expires: {expiresAt.toLocaleString()}
      </p>

      {confirming ? (
        <div className="space-y-2">
          <p className="nf-text-secondary text-sm">
            Cancel this ownership transfer?
          </p>

          <div className="flex flex-wrap gap-2">
            <Button
              variant="danger"
              loading={submitting}
              onClick={() => {
                setConfirming(false);
                void onCancel();
              }}
            >
              Confirm cancellation
            </Button>

            <Button
              variant="outline"
              disabled={submitting}
              onClick={() => setConfirming(false)}
            >
              Keep transfer
            </Button>
          </div>
        </div>
      ) : (
        <Button
          variant="outline"
          disabled={submitting}
          onClick={() => setConfirming(true)}
        >
          Cancel ownership transfer
        </Button>
      )}
    </div>
  );
}
