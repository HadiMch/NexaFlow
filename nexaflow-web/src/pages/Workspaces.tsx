import { useEffect, useState, type FormEvent } from "react";
import { Building2, Pencil, Plus, RefreshCw } from "lucide-react";

import { useAuth } from "../context/AuthContext";
import {
  workspaceService,
  type Workspace,
} from "../services/workspaceService";
import Button from "../components/ui/Button";
import Input from "../components/ui/Input";
import WorkspaceMembersPanel from "../components/workspaces/WorkspaceMembersPanel";

function validName(name: string): boolean {
  const length = name.trim().length;
  return length >= 1 && length <= 120;
}

export default function Workspaces() {
  const { user, refreshSession } = useAuth();

  const [workspaces, setWorkspaces] = useState<Workspace[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  const [newName, setNewName] = useState("");
  const [editingId, setEditingId] = useState<string | null>(null);
  const [editingName, setEditingName] = useState("");
  const [membersWorkspaceId, setMembersWorkspaceId] = useState<string | null>(null);

  useEffect(() => {
    let active = true;

    workspaceService.getAll()
      .then((items) => {
        if (active) {
          setWorkspaces(items);
          setError("");
        }
      })
      .catch(() => {
        if (active) {
          setError("Unable to load workspaces.");
        }
      })
      .finally(() => {
        if (active) {
          setLoading(false);
        }
      });

    return () => {
      active = false;
    };
  }, []);

  async function reloadWorkspaces() {
    setLoading(true);
    setError("");

    try {
      setWorkspaces(await workspaceService.getAll());
    } catch {
      setError("Unable to load workspaces.");
    } finally {
      setLoading(false);
    }
  }

  async function createWorkspace(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (saving || !validName(newName)) {
      setError("Workspace name must contain 1-120 characters.");
      return;
    }

    setSaving(true);
    setError("");
    setSuccess("");

    try {
      await workspaceService.create(newName.trim());
      setNewName("");
      setSuccess("Workspace created successfully.");

      await refreshSession();
      await reloadWorkspaces();
    } catch {
      setError("Unable to create or synchronize the workspace.");
    } finally {
      setSaving(false);
    }
  }

  async function renameWorkspace(workspaceId: string) {
    if (saving || !validName(editingName)) {
      setError("Workspace name must contain 1-120 characters.");
      return;
    }

    setSaving(true);
    setError("");
    setSuccess("");

    try {
      await workspaceService.rename(workspaceId, editingName.trim());
      setEditingId(null);
      setEditingName("");
      setSuccess("Workspace renamed successfully.");

      await refreshSession();
      await reloadWorkspaces();
    } catch {
      setError("Unable to rename or synchronize the workspace.");
    } finally {
      setSaving(false);
    }
  }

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

      <section className="nf-surface space-y-4 p-5">
        <h2 className="nf-text-primary text-lg font-semibold">
          Create Workspace
        </h2>

        <form onSubmit={(event) => void createWorkspace(event)}
          className="flex flex-col gap-3 sm:flex-row sm:items-end">
          <div className="flex-1">
            <Input
              label="Workspace name"
              maxLength={120}
              value={newName}
              disabled={saving}
              onChange={(event) => setNewName(event.target.value)}
              placeholder="Example: Engineering"
              required
            />
          </div>

          <Button
            type="submit"
            icon={<Plus size={16} />}
            loading={saving}
            disabled={!validName(newName)}
          >
            Create
          </Button>
        </form>
      </section>

      {error && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {error}
        </p>
      )}

      {success && (
        <p role="status" className="text-sm text-emerald-600 dark:text-emerald-400">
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
            {workspaces.map((workspace) => {
              const canRename =
                workspace.role === "Owner" ||
                workspace.role === "Admin";

              const editing = editingId === workspace.id;

              return (
                <div
                  key={workspace.id}
                  className="rounded-xl border p-4"
                  style={{ borderColor: "var(--nf-border)" }}
                >
                  {editing ? (
                    <form
                      className="flex flex-col gap-3 sm:flex-row sm:items-end"
                      onSubmit={(event) => {
                        event.preventDefault();
                        void renameWorkspace(workspace.id);
                      }}
                    >
                      <div className="flex-1">
                        <Input
                          label="New workspace name"
                          value={editingName}
                          maxLength={120}
                          disabled={saving}
                          onChange={(event) =>
                            setEditingName(event.target.value)
                          }
                          required
                        />
                      </div>

                      <Button
                        type="submit"
                        size="sm"
                        loading={saving}
                        disabled={!validName(editingName)}
                      >
                        Save
                      </Button>

                      <Button
                        variant="outline"
                        size="sm"
                        disabled={saving}
                        onClick={() => setEditingId(null)}
                      >
                        Cancel
                      </Button>
                    </form>
                  ) : (
                    <div className="flex flex-wrap items-center justify-between gap-3">
                      <div>
                        <h3 className="nf-text-primary font-semibold">
                          {workspace.name}
                        </h3>
                        <p className="nf-text-muted mt-1 text-xs">
                          Your role: {workspace.role}
                        </p>
                      </div>

                      {canRename && (
                        <Button
                          variant="outline"
                          size="sm"
                          icon={<Pencil size={15} />}
                          disabled={saving}
                          onClick={() => {
                            setEditingId(workspace.id);
                            setEditingName(workspace.name);
                            setError("");
                          }}
                        >
                          Rename
                        </Button>
                      )}
                    </div>
                  )}

                  {canRename && !editing && (
                    <div className="mt-3">
                      <Button
                        variant="outline"
                        size="sm"
                        disabled={saving}
                        aria-expanded={membersWorkspaceId === workspace.id}
                        onClick={() => {
                          setMembersWorkspaceId((current) =>
                            current === workspace.id ? null : workspace.id
                          );
                        }}
                      >
                        {membersWorkspaceId === workspace.id
                          ? "Hide members"
                          : "View members"}
                      </Button>
                    </div>
                  )}

                  {canRename && membersWorkspaceId === workspace.id && (
                    <WorkspaceMembersPanel
                      workspaceId={workspace.id}
                      currentUserId={user?.id ?? ""}
                      isOwner={workspace.role === "Owner"}
                    />
                  )}
                </div>
              );
            })}
          </div>
        )}
      </section>
    </div>
  );
}
