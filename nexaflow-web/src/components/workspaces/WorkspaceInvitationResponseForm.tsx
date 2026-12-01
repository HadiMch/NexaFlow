import Button from "../ui/Button";

import useWorkspaceInvitationResponse
  from "../../hooks/useWorkspaceInvitationResponse";

import type {
  WorkspaceInvitationCredentials,
} from "../../types/workspaceInvitation";

interface Props {
  credentials: WorkspaceInvitationCredentials;
  revision: number;
  email: string;
  onCompleted: (status: "Accepted" | "Declined") => void;
  onCancel: () => void;
}

export default function WorkspaceInvitationResponseForm({
  credentials,
  revision,
  email,
  onCompleted,
  onCancel,
}: Props) {
  const {
    previewState,
    submitting,
    error,
    respond,
  } = useWorkspaceInvitationResponse(
    credentials,
    revision,
    onCompleted,
  );

  return (
    <>
      <p className="nf-text-secondary break-all text-sm">
        Signed in as {email}
      </p>

      {previewState.status === "loading" && (
        <p role="status" className="nf-text-muted text-sm">
          Verifying invitation...
        </p>
      )}

      {previewState.status === "error" && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          This invitation is unavailable. Make sure you are signed
          in with the email address that received the invitation.
        </p>
      )}

      {previewState.status === "ready" && (
        <>
          <h2 className="nf-text-primary break-all text-xl font-semibold">
            {previewState.preview.workspaceName}
          </h2>

          <p className="nf-text-secondary text-sm">
            Expires:{" "}
            {new Date(
              previewState.preview.expiresAt,
            ).toLocaleString()}
          </p>

          <p className="nf-text-secondary text-sm">
            {previewState.preview.alreadyMember
              ? "You are already a member of this workspace."
              : "Accept this invitation to join the workspace as a Member."}
          </p>

          {error && (
            <p role="alert" className="text-sm text-red-600 dark:text-red-400">
              {error}
            </p>
          )}

          <div className="flex flex-wrap justify-center gap-3">
            <Button
              variant="outline"
              disabled={submitting}
              onClick={() => void respond(false)}
            >
              Decline Invitation
            </Button>

            {!previewState.preview.alreadyMember && (
              <Button
                disabled={submitting}
                onClick={() => void respond(true)}
              >
                Accept Invitation
              </Button>
            )}
          </div>
        </>
      )}

      <Button
        variant="outline"
        disabled={submitting}
        onClick={onCancel}
      >
        Cancel
      </Button>
    </>
  );
}
