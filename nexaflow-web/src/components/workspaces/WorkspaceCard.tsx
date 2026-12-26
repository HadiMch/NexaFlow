import { useState, type FormEvent } from "react";
import {
  ArrowRightLeft,
  CheckCircle2,
  Building2,
  Clock3,
  Pencil,
  RotateCcw,
  Trash2,
  UsersRound,
} from "lucide-react";

import Button from "../ui/Button";
import Input from "../ui/Input";
import WorkspaceMembersPanel from "./WorkspaceMembersPanel";
import WorkspaceOwnershipTransferSection from "./WorkspaceOwnershipTransferSection";
import { isValidWorkspaceName } from "./workspaceName";

import type { Workspace } from "../../services/workspaceService";

interface WorkspaceCardProps {
  workspace: Workspace;
  isCurrentWorkspace?: boolean;
  onSwitchWorkspace?: () => void;
  onLeaveWorkspace?: () => Promise<boolean>;
  openOwnershipTransfer?: boolean;
  ownershipNavigationKey?: string;
  currentUserId: string;
  saving: boolean;
  editing: boolean;
  membersExpanded: boolean;
  onToggleMembers: () => void;
  onRename: (workspaceId: string, name: string) => Promise<boolean>;
  onRequestDeletion: (workspaceId: string) => Promise<boolean>;
  onRestore: (workspaceId: string) => Promise<boolean>;
  onStartEditing: () => void;
  onFinishEditing: () => void;
  onOwnershipChanged?: () => Promise<void>;
}

export default function WorkspaceCard({
  workspace,
  isCurrentWorkspace = false,
  onSwitchWorkspace,
  onLeaveWorkspace,
  openOwnershipTransfer = false,
  ownershipNavigationKey,
  currentUserId,
  saving,
  editing,
  membersExpanded,
  onToggleMembers,
  onRename,
  onRequestDeletion,
  onRestore,
  onStartEditing,
  onFinishEditing,
  onOwnershipChanged,
}: WorkspaceCardProps) {
  const [editingName, setEditingName] = useState("");
  const [confirmingDeletion, setConfirmingDeletion] = useState(false);
  const [confirmingLeave, setConfirmingLeave] = useState(false);
  const [leaving, setLeaving] = useState(false);
  const [leaveError, setLeaveError] = useState("");

  const pendingDeletion =
    workspace.lifecycleStatus === "PendingDeletion";

  const canManage =
    !pendingDeletion &&
    (workspace.role === "Owner" || workspace.role === "Admin");

  const initials =
    workspace.name
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map((part) => part.charAt(0))
      .join("")
      .toUpperCase() || "WS";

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
    <article
      className={`workspace-card ${pendingDeletion ? "workspace-card--pending" : isCurrentWorkspace ? "workspace-card--current" : ""}`}
      aria-label={`${workspace.name} workspace`}
    >
      {editing ? (
        <form
          className="flex flex-col gap-3 sm:flex-row sm:items-end"
          onSubmit={(event) => void handleRename(event)}
        >
          <div className="min-w-0 flex-1">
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
        <div className="workspace-card__header">
          <div className="workspace-card__identity">
            <div className="workspace-card__avatar" aria-hidden="true">
              <Building2 size={23} />
            </div>

            <div className="min-w-0">
              <p className="workspace-card__eyebrow">
                {pendingDeletion ? "RECOVERY ITEM" : "WORKSPACE"}
              </p>

              <h3 className="workspace-card__name">
                {workspace.name}
              </h3>
              <span className="sr-only">Your role: {workspace.role}</span>

              <div className="workspace-card__badges">
                <span className="workspace-card__badge">
                  {workspace.role === "Owner" ? "Workspace owner" : workspace.role}
                </span>

                {pendingDeletion ? (
                  <span className="workspace-card__badge workspace-card__badge--pending">
                    <Clock3 size={13} aria-hidden="true" />
                    Pending deletion
                  </span>
                ) : isCurrentWorkspace ? (
                  <span className="workspace-card__badge workspace-card__badge--active">
                    Active
                  </span>
                ) : null}
              </div>
            </div>
          </div>

          {!pendingDeletion && (
            <div className="workspace-card__selection">
              <Button
                type="button"
                variant={isCurrentWorkspace ? "outline" : "primary"}
                size="sm"
                icon={isCurrentWorkspace
                  ? <CheckCircle2 size={15} />
                  : <ArrowRightLeft size={15} />}
                disabled={saving || isCurrentWorkspace || !onSwitchWorkspace}
                onClick={onSwitchWorkspace}
              >
                {isCurrentWorkspace ? "Current workspace" : "Switch workspace"}
              </Button>
            </div>
          )}

{canManage && (
            <Button
              variant="outline"
              size="sm"
              icon={<Pencil size={14} />}
              disabled={saving}
              onClick={startEditing}
            >
              Rename
            </Button>
          )}
        </div>
      )}

      {!editing && pendingDeletion && (
        <section
          className="workspace-card__recovery"
          aria-label="Workspace recovery information"
        >
          <div className="min-w-0">
            <h4 className="flex items-center gap-2 nf-text-primary">
              <Clock3 size={15} aria-hidden="true" />
              Workspace in recovery period
            </h4>

            {workspace.deletionRequestedAt && (
              <p>
                Deletion requested:{" "}
                {new Date(workspace.deletionRequestedAt).toLocaleString()}
              </p>
            )}

            {workspace.purgeEligibleAt && (
              <p>
                Scheduled permanent deletion:{" "}
                {new Date(workspace.purgeEligibleAt).toLocaleString()}
              </p>
            )}
          </div>

          {workspace.role === "Owner" && (
            <Button
              variant="secondary"
              size="sm"
              icon={<RotateCcw size={15} />}
              disabled={saving}
              onClick={() => void onRestore(workspace.id)}
            >
              Restore workspace
            </Button>
          )}
        </section>
      )}

      {!editing && workspace.role === "Owner" && !pendingDeletion && (
        confirmingDeletion ? (
          <div
            className="workspace-card__confirmation"
            id={`workspace-delete-confirmation-${workspace.id}`}
            role="group"
            aria-label="Confirm workspace deletion"
          >
            <p className="nf-text-primary font-bold">
              Confirm workspace deletion
            </p>

            <p className="mt-2">
  The workspace enters a 30-day recovery period.
</p>
<p className="mt-1">
  You can restore it before permanent deletion.
</p>

            <div className="mt-4 flex flex-wrap gap-2">
              <Button
                variant="danger"
                size="sm"
                icon={<Trash2 size={14} />}
                disabled={saving}
                onClick={async () => {
                  const requested = await onRequestDeletion(workspace.id);
                  if (requested) setConfirmingDeletion(false);
                }}
              >
                Confirm deletion
              </Button>

              <Button
                variant="outline"
                size="sm"
                disabled={saving}
                onClick={() => setConfirmingDeletion(false)}
              >
                Cancel
              </Button>
            </div>
          </div>
        ) : null
      )}

      {!editing && !pendingDeletion &&
        (workspace.role === "Member" || workspace.role === "Admin") &&
        onLeaveWorkspace && (
          <div className="mt-3">
            {confirmingLeave ? (
              <div
                className="workspace-card__confirmation"
                role="group"
                aria-label="Confirm workspace departure"
              >
                <p className="nf-text-primary font-bold">
                  Leave {workspace.name}?
                </p>

                <p className="mt-2 text-sm">
                  You will lose access to this workspace. Its business data
                  and other members will not be affected.
                  You will need a new invitation to rejoin.
                </p>

                {leaveError && <p role="alert">{leaveError}</p>}

                <div className="mt-4 flex flex-wrap gap-2">
                  <Button
                    variant="danger"
                    size="sm"
                    disabled={saving || leaving}
                    loading={leaving}
                    onClick={async () => {
                      if (leaving || saving) return;

                      setLeaving(true);
                      setLeaveError("");

                      try {
                        if (await onLeaveWorkspace()) {
                          setConfirmingLeave(false);
                        } else {
                          setLeaveError("Unable to leave this workspace.");
                        }
                      } catch {
                        setLeaveError("Unable to leave this workspace.");
                      } finally {
                        setLeaving(false);
                      }
                    }}
                  >
                    Confirm departure
                  </Button>

                  <Button
                    variant="outline"
                    size="sm"
                    disabled={leaving}
                    onClick={() => {
                      setConfirmingLeave(false);
                      setLeaveError("");
                    }}
                  >
                    Cancel
                  </Button>
                </div>
              </div>
            ) : (
              <Button
                variant="outline"
                size="sm"
                disabled={saving || leaving}
                onClick={() => setConfirmingLeave(true)}
              >
                Leave workspace
              </Button>
            )}
          </div>
        )}

      {/* Persistent target for the delete confirmation control. */}
      {!editing && workspace.role === "Owner" && !pendingDeletion && !confirmingDeletion && (
        <div
          id={`workspace-delete-confirmation-${workspace.id}`}
          className="workspace-card__confirmation"
          role="group"
          aria-label="Confirm workspace deletion"
          hidden
        />
      )}
      {!editing && (
        <div className="workspace-card__actions">
          {workspace.role === "Owner" && !pendingDeletion && (
            <Button
              variant="outline"
              size="sm"
              icon={<Trash2 size={14} />}
              disabled={saving}
              className={confirmingDeletion ? "workspace-card__action--active" : ""}
              aria-expanded={confirmingDeletion}
              aria-controls={`workspace-delete-confirmation-${workspace.id}`}
              onClick={() => setConfirmingDeletion(true)}
            >
              Delete workspace
            </Button>
          )}

          {canManage && (
            <Button
              variant="outline"
              size="sm"
              icon={<UsersRound size={15} />}
              disabled={saving}
              className={membersExpanded ? "workspace-card__action--active" : ""}
              aria-expanded={membersExpanded}
              aria-controls={`workspace-members-${workspace.id}`}
              onClick={onToggleMembers}
            >
              {membersExpanded ? "Hide members" : "View members"}
            </Button>
          )}

          {!editing && !pendingDeletion && onOwnershipChanged && (
            <div className="workspace-card__ownership">
              <WorkspaceOwnershipTransferSection
                key={ownershipNavigationKey ?? workspace.id}
                initiallyExpanded={openOwnershipTransfer}
                workspace={workspace}
                currentUserId={currentUserId}
                disabled={saving}
                onCompleted={onOwnershipChanged}
              />
            </div>
          )}
        </div>
      )}

      {canManage && (
        <div
          id={`workspace-members-${workspace.id}`}
          className="workspace-card__members"
          hidden={!membersExpanded}
        >
          {membersExpanded && (
            <WorkspaceMembersPanel
              workspaceId={workspace.id}
              currentUserId={currentUserId}
              isOwner={workspace.role === "Owner"}
              isAdmin={workspace.role === "Admin"}
            />
          )}
        </div>
      )}

      <span className="sr-only">
        Workspace identifier: {workspace.id}. Initials: {initials}.
      </span>
    </article>
  );
}
