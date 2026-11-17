import { Building2 } from "lucide-react";
import { useState } from "react";
import { useAuth } from "../../context/AuthContext";
import {getWorkspaceId, selectWorkspace,} from "../../services/workspaceSelection";

export default function WorkspaceSelector() {
  const { user } = useAuth();
  const [error, setError] = useState("");

  if (!user || user.workspaces.length === 0) {
    return null;
  }

  const selectedId = getWorkspaceId() ?? "";

  function handleChange(workspaceId: string) {
    if (workspaceId === selectedId) return;

    try {
      setError("");

      selectWorkspace(user!, workspaceId);

      // Discard existing page state, pending UI
      // updates and workspace-specific in-memory data.
      // The new page initializes the selected workspace
      // from the validated session preference.
      window.location.reload();
    } catch {
      setError("Unable to switch workspace.");
    }
  }

  return (
    <div className="min-w-0">
      <div className="flex items-center gap-2">
        <Building2
          size={17}
          aria-hidden="true"
          className="nf-text-muted shrink-0"
        />

        <label htmlFor="nexaflow-workspace-select" className="sr-only">
          Active workspace
        </label>

        <select
          id="nexaflow-workspace-select"
          aria-label="Active workspace"
          value={selectedId}
          onChange={(event) => handleChange(event.target.value)}
          disabled={user.workspaces.length === 1}
          className="nf-focusable max-w-40 min-w-0 rounded-lg border px-2 py-2 text-xs font-semibold sm:max-w-52"
          style={{
            color: "var(--nf-text-primary)",
            background: "var(--nf-surface)",
            borderColor: "var(--nf-border)",
          }}
        >
          {user.workspaces.map((workspace) => (
            <option key={workspace.id} value={workspace.id}>
              {workspace.name}
            </option>
          ))}
        </select>
      </div>

      {error && (
        <p role="alert" className="mt-1 text-xs text-red-600 dark:text-red-400">
          {error}
        </p>
      )}
    </div>
  );
}
