import { useState } from "react";
import { Building2, RefreshCw } from "lucide-react";

import { useAuth } from "../context/AuthContext";
import Button from "../components/ui/Button";
import WorkspaceCreateForm from "../components/workspaces/WorkspaceCreateForm";
import WorkspaceCard from "../components/workspaces/WorkspaceCard";
import useWorkspaces from "../hooks/useWorkspaces";

export default function Workspaces() {
  const { user } = useAuth();

  return (
    <WorkspaceManagementContent
      key={`${user?.id ?? ""}:${user?.sessionId ?? ""}`}
    />
  );
}

function WorkspaceManagementContent() {
  const { user } = useAuth();

  const {
    workspaces,
    loading,
    saving,
    error,
    success,
    reloadWorkspaces,
    synchronizeOwnership,
    createWorkspace,
    renameWorkspace,
    requestWorkspaceDeletion,
    restoreWorkspace,
    clearError,
  } = useWorkspaces();

  const [membersWorkspaceId, setMembersWorkspaceId] = useState<string | null>(
    null,
  );

  const [editingWorkspaceId, setEditingWorkspaceId] = useState<string | null>(
    null,
  );

  return (
    <div className="nf-page space-y-6 pb-8">
      <header className="space-y-2">
        <div className="flex items-center gap-3">
          <Building2 className="text-indigo-500" size={28} />

          <h1 className="nf-text-primary text-2xl font-bold">
            Workspace Management
          </h1>
        </div>

        <p className="nf-text-secondary text-sm">
          Create and manage your business workspaces.
        </p>
      </header>

      <WorkspaceCreateForm saving={saving} onCreate={createWorkspace} />

      {error && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {error}
        </p>
      )}

      {success && (
        <p
          role="status"
          className="text-sm text-emerald-600 dark:text-emerald-400"
        >
          {success}
        </p>
      )}

      <section className="nf-surface space-y-4 p-5">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h2 className="nf-text-primary text-lg font-semibold">
            Your Workspaces
          </h2>

          <Button
            variant="outline"
            size="sm"
            icon={<RefreshCw size={15} />}
            onClick={() => void reloadWorkspaces()}
            disabled={loading || saving}
          >
            Refresh
          </Button>
        </div>

        {loading ? (
          <p role="status" className="nf-text-muted text-sm">
            Loading workspaces...
          </p>
        ) : workspaces.length === 0 ? (
          <p className="nf-text-muted text-sm">
            No workspaces yet. Create your first workspace above.
          </p>
        ) : (
          <div className="space-y-3">
            {workspaces.map((workspace) => (
              <WorkspaceCard
                key={`${user?.id ?? ""}:${user?.sessionId ?? ""}:${workspace.id}`}
                workspace={workspace}
                currentUserId={user?.id ?? ""}
                saving={saving}
                editing={editingWorkspaceId === workspace.id}
                membersExpanded={membersWorkspaceId === workspace.id}
                onToggleMembers={() => {
                  setMembersWorkspaceId((current) =>
                    current === workspace.id ? null : workspace.id,
                  );
                }}
                onRename={renameWorkspace}
                onRequestDeletion={requestWorkspaceDeletion}
                onRestore={restoreWorkspace}
                onOwnershipChanged={synchronizeOwnership}
                onStartEditing={() => {
                  setEditingWorkspaceId(workspace.id);
                  clearError();
                }}
                onFinishEditing={() => setEditingWorkspaceId(null)}
              />
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
