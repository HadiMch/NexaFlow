import { useEffect, useState } from "react";
import { useLocation } from "react-router";
import {
  Archive,
  Building2,
  Clock3,
  RefreshCw,
  Search,
  ShieldCheck,
  Sparkles,
} from "lucide-react";

import { useAuth } from "../context/AuthContext";
import Button from "../components/ui/Button";
import Input from "../components/ui/Input";
import WorkspaceCreateForm from "../components/workspaces/WorkspaceCreateForm";
import WorkspaceCard from "../components/workspaces/WorkspaceCard";
import useWorkspaces from "../hooks/useWorkspaces";
import { workspaceService } from "../services/workspaceService";
import { getWorkspaceId, selectWorkspaceAndPersist } from "../services/workspaceSelection";

import "../styles/workspaces.css";

type WorkspaceView = "active" | "deleted";

export default function Workspaces() {
  const location = useLocation();
  const { user } = useAuth();

  return (
    <WorkspaceManagementContent
      key={`${user?.id ?? ""}:${user?.sessionId ?? ""}:${new URLSearchParams(location.search).has("transferWorkspace") ? location.key : "directory"}`}
    />
  );
}

function WorkspaceManagementContent() {
  const location = useLocation();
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

  const [membersWorkspaceId, setMembersWorkspaceId] =
    useState<string | null>(null);

  const [editingWorkspaceId, setEditingWorkspaceId] =
    useState<string | null>(null);

  const [requestedView, setView] = useState<WorkspaceView | null>(null);
  const [search, setSearch] = useState("");
  const [selectionError, setSelectionError] = useState("");
  const currentWorkspaceId = getWorkspaceId();

  async function handleWorkspaceSwitch(workspaceId: string) {
    if (!user || saving || workspaceId === currentWorkspaceId) return;

    try {
      setSelectionError("");
      await selectWorkspaceAndPersist(user, workspaceId);
      window.location.reload();
    } catch {
      setSelectionError("Unable to switch workspace.");
    }
  }

  const navigationParams = new URLSearchParams(location.search);
  const requestedWorkspaceId = navigationParams.get("workspace");
  const requestedTransferId = navigationParams.get("transferWorkspace");


  const matchedWorkspace = workspaces.find(
    (workspace) => workspace.id === requestedWorkspaceId,
  );

  const matchedWorkspaceId = matchedWorkspace?.id;

  const activeWorkspaces = workspaces.filter(
    (workspace) => workspace.lifecycleStatus !== "PendingDeletion",
  );

  const deletedWorkspaces = workspaces.filter(
    (workspace) => workspace.lifecycleStatus === "PendingDeletion",
  );

  const view: WorkspaceView =
    requestedView ??
    (
      matchedWorkspace?.lifecycleStatus === "PendingDeletion" ||
      (
        !loading &&
        !matchedWorkspaceId &&
        activeWorkspaces.length === 0 &&
        deletedWorkspaces.length > 0
      )
        ? "deleted"
        : "active"
    );

  const selectedWorkspaces =
    view === "active" ? activeWorkspaces : deletedWorkspaces;

  const normalizedSearch = search.trim().toLocaleLowerCase();

  const visibleWorkspaces = selectedWorkspaces.filter((workspace) =>
    `${workspace.name} ${workspace.role}`
      .toLocaleLowerCase()
      .includes(normalizedSearch),
  );

  const ownedCount = activeWorkspaces.filter(
    (workspace) => workspace.role === "Owner",
  ).length;


  useEffect(() => {
    if (loading || !matchedWorkspaceId) return;

    const belongsToDeleted =
      matchedWorkspace?.lifecycleStatus === "PendingDeletion";

    if ((view === "deleted") !== belongsToDeleted) return;

    document
      .getElementById(`workspace-card-${matchedWorkspaceId}`)
      ?.scrollIntoView?.({
        block: "center",
        behavior: "auto",
      });
  }, [
    loading,
    matchedWorkspaceId,
    matchedWorkspace?.lifecycleStatus,
    view,
  ]);

  return (
    <div className="workspace-hub space-y-6">
      <header className="workspace-hub__hero">
        <div className="flex flex-wrap items-start justify-between gap-5">
          <div className="min-w-0">
            <div className="workspace-hub__eyebrow flex items-center gap-2">
              <Sparkles size={14} aria-hidden="true" />
              Workspace control center
            </div>

            <h1>Your workspaces.</h1>

            <p>
              One place to organize your teams, manage access,
              and keep every part of your business connected.
            </p>
          </div>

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
      </header>

      <section
        className="workspace-hub__stats"
        aria-label="Workspace overview"
      >
        <article className="workspace-hub__stat">
          <span className="workspace-hub__stat-icon">
            <Building2 size={21} aria-hidden="true" />
          </span>
          <div>
            <p className="workspace-hub__stat-label">
              Active workspaces
            </p>
            <strong className="workspace-hub__stat-value">
              {activeWorkspaces.length}
            </strong>
          </div>
        </article>

        <article className="workspace-hub__stat">
          <span className="workspace-hub__stat-icon">
            <Archive size={21} aria-hidden="true" />
          </span>
          <div>
            <p className="workspace-hub__stat-label">
              Recently deleted
            </p>
            <strong className="workspace-hub__stat-value">
              {deletedWorkspaces.length}
            </strong>
          </div>
        </article>

        <article className="workspace-hub__stat">
          <span className="workspace-hub__stat-icon">
            <ShieldCheck size={21} aria-hidden="true" />
          </span>
          <div>
            <p className="workspace-hub__stat-label">
              Owned by you
            </p>
            <strong className="workspace-hub__stat-value">
              {ownedCount}
            </strong>
          </div>
        </article>
      </section>

      <WorkspaceCreateForm
        saving={saving}
        onCreate={createWorkspace}
      />

      {selectionError && (
        <p role="alert" className="rounded-xl border border-red-500/30 bg-red-500/5 p-3 text-sm text-red-600 dark:text-red-400">
          {selectionError}
        </p>
      )}

      {error && (
        <p
          role="alert"
          className="rounded-xl border border-red-500/30 bg-red-500/5 p-3 text-sm text-red-600 dark:text-red-400"
        >
          {error}
        </p>
      )}

      {success && (
        <p
          role="status"
          className="rounded-xl border border-emerald-500/30 bg-emerald-500/5 p-3 text-sm text-emerald-600 dark:text-emerald-400"
        >
          {success}
        </p>
      )}

      <section
        className="workspace-hub__directory"
        aria-label="Workspace directory"
      >
        <div className="workspace-hub__directory-header">
          <div>
            <p className="workspace-hub__section-eyebrow">
              Your organization
            </p>
            <h2 className="workspace-hub__directory-title">
              Workspace library
            </h2>
          </div>

          <span className="workspace-card__badge">
            {workspaces.length} total
          </span>
        </div>

        <div className="workspace-hub__toolbar">
          <div
            className="workspace-hub__tabs"
            role="group"
            aria-label="Workspace status filter"
          >
            <button
              type="button"
              className="workspace-hub__tab"
              aria-pressed={view === "active"}
              onClick={() => setView("active")}
            >
              <Building2 size={15} aria-hidden="true" />
              Active
              <span className="workspace-hub__tab-count">
                {activeWorkspaces.length}
              </span>
            </button>

            <button
              type="button"
              className="workspace-hub__tab"
              aria-pressed={view === "deleted"}
              onClick={() => setView("deleted")}
            >
              <Archive size={15} aria-hidden="true" />
              Recently Deleted
              <span className="workspace-hub__tab-count">
                {deletedWorkspaces.length}
              </span>
            </button>
          </div>

          <div className="workspace-hub__search">
            <Input
              aria-label="Search workspaces"
              placeholder="Search workspaces..."
              leadingIcon={<Search size={17} />}
              value={search}
              onChange={(event) => setSearch(event.target.value)}
            />
          </div>
        </div>

        {view === "deleted" && (
          <div className="workspace-hub__recovery-notice">
            <Clock3
              size={19}
              className="mt-0.5 shrink-0 text-amber-600"
              aria-hidden="true"
            />
            <div>
              <p className="nf-text-primary text-sm font-semibold">
                Workspace recovery
              </p>
              <p className="nf-text-secondary mt-1 text-xs leading-relaxed">
                Workspaces awaiting permanent deletion are kept separate
                from your active workspace directory. Eligible owners
                can restore them during the recovery period.
              </p>
            </div>
          </div>
        )}

        {loading ? (
          <div
            role="status"
            className="workspace-hub__empty nf-text-muted"
          >
            Loading your workspaces...
          </div>
        ) : visibleWorkspaces.length === 0 ? (
          <div className="workspace-hub__empty">
            <div className="workspace-hub__empty-icon">
              {view === "active" ? (
                <Building2 size={25} aria-hidden="true" />
              ) : (
                <Archive size={25} aria-hidden="true" />
              )}
            </div>

            <h3 className="nf-text-primary font-bold">
              {normalizedSearch
                ? "No matching workspaces"
                : view === "active"
                  ? "Your workspace library is ready"
                  : "Nothing in recovery"}
            </h3>

            <p className="nf-text-muted mt-2 text-sm">
              {normalizedSearch
                ? "Try another search term."
                : view === "active"
                  ? "Create your first workspace to start organizing your business."
                  : "Workspaces awaiting deletion will appear here, separately from your active workspaces."}
            </p>
          </div>
        ) : (
          <div className="workspace-hub__list">
            {visibleWorkspaces.map((workspace) => (
              <div
                key={workspace.id}
                id={`workspace-card-${workspace.id}`}
                className={
                  matchedWorkspaceId === workspace.id
                    ? "nf-search-target"
                    : undefined
                }
              >
                <WorkspaceCard
                  key={`${user?.id ?? ""}:${user?.sessionId ?? ""}:${workspace.id}`}
                  workspace={workspace}
                  isCurrentWorkspace={workspace.id === currentWorkspaceId}
                  onSwitchWorkspace={
                    user?.workspaces.some((item) => item.id === workspace.id)
                      ? () => handleWorkspaceSwitch(workspace.id)
                      : undefined
                  }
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
                  onRequestDeletion={async (workspaceId) => {
                    const requested = await requestWorkspaceDeletion(workspaceId);

                    if (requested) {
                      setView("deleted");
                    }

                    return requested;
                  }}
                  onRestore={async (workspaceId) => {
                    const restored = await restoreWorkspace(workspaceId);

                    if (restored) {
                      setView("active");
                    }

                    return restored;
                  }}
                  onLeaveWorkspace={async () => {
                    if (!user || saving) return false;

                    await workspaceService.leaveWorkspace(workspace.id);

                    try {
                      await synchronizeOwnership();
                    } finally {
                      window.location.reload();
                    }

                    return true;
                  }}
                  openOwnershipTransfer={
                    requestedTransferId === workspace.id &&
                    workspace.lifecycleStatus === "Active"
                  }
                  ownershipNavigationKey={
                    requestedTransferId === workspace.id
                      ? `${workspace.id}:${location.key}`
                      : workspace.id
                  }
                  onOwnershipChanged={synchronizeOwnership}
                  onStartEditing={() => {
                    setEditingWorkspaceId(workspace.id);
                    clearError();
                  }}
                  onFinishEditing={() => setEditingWorkspaceId(null)}
                />
              </div>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
