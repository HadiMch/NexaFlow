import Button from "../ui/Button";

import type {
  WorkspaceInvitation,
} from "../../types/workspaceInvitation";

interface Props {
  invitations: WorkspaceInvitation[];
  disabled: boolean;
  onRevoke: (invitation: WorkspaceInvitation) => void;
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
