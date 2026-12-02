import { useState, type FormEvent } from "react";
import { Pencil } from "lucide-react";

import Button from "../ui/Button";
import Input from "../ui/Input";
import WorkspaceMembersPanel from "./WorkspaceMembersPanel";
import WorkspaceOwnershipTransferSection from "./WorkspaceOwnershipTransferSection";
import { isValidWorkspaceName } from "./workspaceName";

import type { Workspace } from "../../services/workspaceService";

interface WorkspaceCardProps {
  workspace: Workspace;
  currentUserId: string;
  saving: boolean;
  editing: boolean;
  membersExpanded: boolean;
  onToggleMembers: () => void;
  onRename: (workspaceId: string, name: string) => Promise<boolean>;
  onStartEditing: () => void;
  onFinishEditing: () => void;
  onOwnershipChanged?: () => Promise<void>;
}

export default function WorkspaceCard({
  workspace,
  currentUserId,
  saving,
  editing,
  membersExpanded,
  onToggleMembers,
  onRename,
  onStartEditing,
  onFinishEditing,
  onOwnershipChanged,
}: WorkspaceCardProps) {
  const [editingName, setEditingName] = useState("");

  const canManage = workspace.role === "Owner" || workspace.role === "Admin";

  function startEditing() {
    setEditingName(workspace.name);
    onStartEditing();
  }

  async function handleRename(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (saving || !isValidWorkspaceName(editingName)) {
      return;
    }

    const renamed = await onRename(workspace.id, editingName);

    if (renamed) {
      onFinishEditing();
      setEditingName("");
    }
  }

  return (
    <div
      className="rounded-xl border p-4"
      style={{ borderColor: "var(--nf-border)" }}
    >
      {editing ? (
        <form
          className="flex flex-col gap-3 sm:flex-row sm:items-end"
          onSubmit={(event) => void handleRename(event)}
        >
          <div className="flex-1">
            <Input
              label="New workspace name"
              value={editingName}
              maxLength={120}
              disabled={saving}
              onChange={(event) => setEditingName(event.target.value)}
              required
            />
          </div>

          <Button
            type="submit"
            size="sm"
            loading={saving}
            disabled={saving || !isValidWorkspaceName(editingName)}
          >
            Save
          </Button>

          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={saving}
            onClick={onFinishEditing}
          >
            Cancel
          </Button>
        </form>
      ) : (
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h3 className="nf-text-primary font-semibold">{workspace.name}</h3>

            <p className="nf-text-muted mt-1 text-xs">
              Your role: {workspace.role}
            </p>
          </div>

          {canManage && (
            <Button
              variant="outline"
              size="sm"
              icon={<Pencil size={15} />}
              disabled={saving}
              onClick={startEditing}
            >
              Rename
            </Button>
          )}
        </div>
      )}

      {canManage && !editing && (
        <div className="mt-3">
          <Button
            variant="outline"
            size="sm"
            disabled={saving}
            aria-expanded={membersExpanded}
            onClick={onToggleMembers}
          >
            {membersExpanded ? "Hide members" : "View members"}
          </Button>
        </div>
      )}

      {!editing && onOwnershipChanged && (
        <WorkspaceOwnershipTransferSection
          workspace={workspace}
          currentUserId={currentUserId}
          disabled={saving}
          onCompleted={onOwnershipChanged}
        />
      )}

      {canManage && membersExpanded && (
        <WorkspaceMembersPanel
          workspaceId={workspace.id}
          currentUserId={currentUserId}
          isOwner={workspace.role === "Owner"}
        />
      )}
    </div>
  );
}
