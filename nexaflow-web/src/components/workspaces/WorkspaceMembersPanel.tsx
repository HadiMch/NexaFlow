import { RefreshCw, UsersRound } from "lucide-react";

import Button from "../ui/Button";
import WorkspaceMemberAddForm from "./WorkspaceMemberAddForm";
import WorkspaceMemberEmailAddForm from "./WorkspaceMemberEmailAddForm";
import WorkspaceMemberList from "./WorkspaceMemberList";
import WorkspaceMemberRemovalDialog from "./WorkspaceMemberRemovalDialog";
import useWorkspaceMembers from "./useWorkspaceMembers";

interface WorkspaceMembersPanelProps {
  workspaceId: string;
  currentUserId: string;
  isOwner: boolean;
}

export default function WorkspaceMembersPanel({
  workspaceId,
  currentUserId,
  isOwner,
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
      className="mt-4 space-y-4 border-t pt-4"
      style={{ borderColor: "var(--nf-border)" }}
    >
      <div className="flex items-center justify-between gap-3">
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
        <WorkspaceMemberEmailAddForm
          key={`email:${workspaceId}`}
          workspaceId={workspaceId}
          onAdded={refresh}
        />
      )}

      {isOwner && (
        <WorkspaceMemberAddForm
          key={workspaceId}
          workspaceId={workspaceId}
          currentUserId={currentUserId}
          onAdded={refresh}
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
