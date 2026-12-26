import { useState } from "react";
import { Mail, RefreshCw } from "lucide-react";

import Button from "../ui/Button";
import WorkspaceInvitationForm from "./WorkspaceInvitationForm";
import WorkspaceInvitationList from "./WorkspaceInvitationList";
import WorkspaceInvitationPagination from "./WorkspaceInvitationPagination";
import useWorkspaceInvitations from "./useWorkspaceInvitations";

import type {
  WorkspaceInvitation,
} from "../../types/workspaceInvitation";

interface Props {
  workspaceId: string;
}

export default function WorkspaceInvitationsPanel({
  workspaceId,
}: Props) {
  return (
    <InvitationManagement
      key={workspaceId}
      workspaceId={workspaceId}
    />
  );
}

function InvitationManagement({ workspaceId }: Props) {
  const {
    page,
    canGoNext,
    canGoPrevious,
    nextPage,
    previousPage,
    invitations,
    loading,
    error,
    actionError,
    revoking,
    refresh,
    revoke,
  } = useWorkspaceInvitations(workspaceId);

  const [selected, setSelected] =
    useState<WorkspaceInvitation | null>(null);

  async function confirmRevocation() {
    if (!selected || revoking) return;

    if (await revoke(selected.id)) {
      setSelected(null);
    }
  }

  return (
    <section
      aria-label="Invitation management"
      className="workspace-invitations-panel space-y-4 rounded-xl border p-4"
      style={{ borderColor: "var(--nf-border)" }}
    >
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-2">
          <Mail size={18} aria-hidden="true" />

          <h5 className="nf-text-primary text-sm font-semibold">
            Workspace Invitations
          </h5>
        </div>

        <Button
          variant="outline"
          size="sm"
          icon={<RefreshCw size={14} />}
          disabled={loading || revoking}
          onClick={refresh}
        >
          Refresh invitations
        </Button>
      </div>

      <WorkspaceInvitationForm
        workspaceId={workspaceId}
        onRequested={refresh}
      />

      {actionError && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {actionError}
        </p>
      )}

      {selected && (
        <div
          role="group"
          aria-label="Confirm invitation revocation"
          className="space-y-3 rounded-xl border p-3"
          style={{ borderColor: "var(--nf-border)" }}
        >
          <p className="nf-text-primary break-all text-sm">
            Revoke the invitation for {selected.recipientEmail}?
            The existing invitation link will become invalid.
          </p>

          <div className="flex flex-wrap gap-2">
            <Button
              variant="outline"
              disabled={revoking}
              onClick={() => setSelected(null)}
            >
              Cancel revocation
            </Button>

            <Button
              loading={revoking}
              disabled={revoking}
              onClick={() => void confirmRevocation()}
            >
              Confirm revocation
            </Button>
          </div>
        </div>
      )}

      {loading ? (
        <p role="status" className="nf-text-muted text-sm">
          Loading invitations...
        </p>
      ) : error ? (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          Unable to load workspace invitations.
        </p>
      ) : page > 1 && invitations.length === 0 ? (
        <p role="status" className="nf-text-muted text-sm">
          No invitations on this page.
          Return to the previous page or refresh the list.
        </p>
      ) : (
        <WorkspaceInvitationList
          invitations={invitations}
          disabled={revoking || selected !== null}
          onRevoke={setSelected}
        />
      )}

      <WorkspaceInvitationPagination
        page={page}
        canGoNext={canGoNext}
        canGoPrevious={canGoPrevious}
        disabled={loading || revoking || selected !== null}
        onNext={nextPage}
        onPrevious={previousPage}
      />
    </section>
  );
}
