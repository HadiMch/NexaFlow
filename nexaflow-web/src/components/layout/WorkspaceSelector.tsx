import { Building2, ChevronDown } from "lucide-react";
import { useId, useState } from "react";

import { useAuth } from "../../context/AuthContext";
import {
  getWorkspaceId,
  selectWorkspaceAndPersist,
} from "../../services/workspaceSelection";

export default function WorkspaceSelector() {
  const { user } = useAuth();
  const [error, setError] = useState("");
  const selectId = useId();

  if (!user || user.workspaces.length === 0) {
    return null;
  }

  const selectedId = getWorkspaceId() ?? "";

  async function handleChange(workspaceId: string) {
    if (workspaceId === selectedId || !user) return;

    try {
      setError("");

      await selectWorkspaceAndPersist(user, workspaceId);

      window.location.reload();
    } catch {
      setError("Unable to switch workspace.");
    }
  }

  return (
    <div className="nf-topbar-workspace-control">
      <label htmlFor={selectId} className="sr-only">
        Active workspace
      </label>

      <div className="nf-topbar-workspace-field">
        <Building2
          size={17}
          strokeWidth={1.8}
          aria-hidden="true"
          className="nf-topbar-workspace-symbol"
        />

        <select
          id={selectId}
          aria-label="Active workspace"
          value={selectedId}
          onChange={(event) => handleChange(event.target.value)}
          className="nf-topbar-workspace-select nf-focusable"
        >
          {user.workspaces.map((workspace) => (
            <option key={workspace.id} value={workspace.id}>
              {workspace.name}
            </option>
          ))}
        </select>

        <ChevronDown
            size={14}
            aria-hidden="true"
            className="nf-topbar-workspace-chevron"
          />
      </div>

      {error && (
        <p role="alert" className="nf-topbar-workspace-error">
          {error}
        </p>
      )}
    </div>
  );
}
