import Button from "../ui/Button";

import type {
  WorkspaceInvitation,
} from "../../types/workspaceInvitation";

interface Props {
  invitations: WorkspaceInvitation[];
  disabled: boolean;
  onRevoke: (invitation: WorkspaceInvitation) => void;
}

function deliveryLabel(invitation: WorkspaceInvitation): string {
  switch (invitation.deliveryStatus) {
    case "Pending":
      return "Queued for delivery";
    case "Processing":
      return "Sending";
    case "Delivered":
      return "Sent to mail server";
    case "Failed":
      return "Delivery failed";
    case "Cancelled":
      return "Delivery cancelled";
    default:
      return "Delivery information unavailable";
  }
}

function formatDate(value: string): string {
  const date = new Date(value);

  return Number.isNaN(date.getTime())
    ? "Unavailable"
    : date.toLocaleString();
}

export default function WorkspaceInvitationList({
  invitations,
  disabled,
  onRevoke,
}: Props) {
  if (invitations.length === 0) {
    return (
      <p className="nf-text-muted text-sm">
        No invitations have been recorded.
      </p>
    );
  }

  return (
    <ul aria-label="Workspace invitations" className="space-y-2">
      {invitations.map((invitation) => (
        <li
          key={invitation.id}
          className="flex flex-wrap items-center justify-between gap-3 rounded-xl border p-3"
          style={{ borderColor: "var(--nf-border)" }}
        >
          <div className="min-w-0 space-y-1">
            <p className="nf-text-primary break-all text-sm font-medium">
              {invitation.recipientEmail}
            </p>

            <p className="nf-text-secondary text-xs">
              Status: {invitation.status}
            </p>

            <p className="nf-text-muted text-xs">
              Created: {formatDate(invitation.createdAt)}
            </p>

            <p
              className={`text-xs font-medium ${
                invitation.deliveryStatus === "Delivered"
                  ? "text-emerald-600 dark:text-emerald-400"
                  : invitation.deliveryStatus === "Failed"
                    ? "text-red-600 dark:text-red-400"
                    : invitation.deliveryStatus === "Pending" ||
                        invitation.deliveryStatus === "Processing"
                      ? "text-amber-600 dark:text-amber-400"
                      : "nf-text-muted"
              }`}
            >
              Email: {deliveryLabel(invitation)}
            </p>

            {invitation.deliveryStatus === "Delivered" &&
              invitation.deliveredAt && (
                <p className="nf-text-muted text-xs">
                  Sent: {formatDate(invitation.deliveredAt)}
                </p>
              )}

            <p className="nf-text-muted text-xs">
              {invitation.deliveryStatus === "Delivered"
                ? "Ask the recipient to check their inbox or spam folder."
                : invitation.deliveryStatus === "Failed"
                  ? "Email delivery could not be completed."
                  : ""}
            </p>

            <p className="nf-text-muted text-xs">
              Expires: {formatDate(invitation.expiresAt)}
            </p>
          </div>

          {invitation.status === "Pending" && (
            <Button
              variant="outline"
              size="sm"
              disabled={disabled}
              onClick={() => onRevoke(invitation)}
            >
              Revoke
            </Button>
          )}
        </li>
      ))}
    </ul>
  );
}
