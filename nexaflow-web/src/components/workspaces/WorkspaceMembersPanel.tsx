import { RefreshCw, UsersRound } from "lucide-react";

import Button from "../ui/Button";
import WorkspaceInvitationsPanel from "./WorkspaceInvitationsPanel";
import WorkspaceMemberList from "./WorkspaceMemberList";
import WorkspaceMemberRemovalDialog from "./WorkspaceMemberRemovalDialog";
import useWorkspaceMembers from "./useWorkspaceMembers";

interface WorkspaceMembersPanelProps {
  workspaceId: string;
  currentUserId: string;
  isOwner: boolean;
  isAdmin?: boolean;
}

export default function WorkspaceMembersPanel({
  workspaceId,
  currentUserId,
  isOwner,
  isAdmin = false,
}: WorkspaceMembersPanelProps) {
  const {
    loading,
    error,
    members,
    refresh,
    memberToRemove,
    currentRemovalError,
    removing,
    requestRemoval,
    cancelRemoval,
    confirmRemoval,
  } = useWorkspaceMembers(workspaceId);

  return (
    <section
      aria-label="Workspace members"
      className="workspace-members-panel mt-4 space-y-4 border-t pt-4"
      style={{ borderColor: "var(--nf-border)" }}
    >
      <div className="workspace-members-panel__header flex items-center justify-between gap-3">
        <div className="flex items-center gap-2">
          <UsersRound size={18} aria-hidden="true" className="nf-text-muted" />

          <h4 className="nf-text-primary text-sm font-semibold">Members</h4>
        </div>

        <Button
          variant="outline"
          size="sm"
          disabled={loading}
          icon={<RefreshCw size={14} />}
          onClick={refresh}
        >
          Refresh members
        </Button>
      </div>

      {isOwner && (
        <WorkspaceInvitationsPanel
          key={`${currentUserId}:${workspaceId}`}
          workspaceId={workspaceId}
        />
      )}

      {currentRemovalError && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {currentRemovalError}
        </p>
      )}

      {loading ? (
        <p role="status" className="nf-text-muted text-sm">
          Loading members...
        </p>
      ) : error ? (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          Unable to load workspace members.
        </p>
      ) : members.length === 0 ? (
        <p className="nf-text-muted text-sm">
          No members were returned for this workspace.
        </p>
      ) : (
        <WorkspaceMemberList
          workspaceId={workspaceId}
          currentUserId={currentUserId}
          isOwner={isOwner}
          isAdmin={isAdmin}
          members={members}
          onUpdated={refresh}
          onRemove={requestRemoval}
        />
      )}

      <WorkspaceMemberRemovalDialog
        member={memberToRemove}
        loading={removing}
        onConfirm={() => void confirmRemoval()}
        onCancel={cancelRemoval}
      />
    </section>
  );
}
