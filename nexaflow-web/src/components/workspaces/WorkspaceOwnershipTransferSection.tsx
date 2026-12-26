import { useState } from "react";

import Button from "../ui/Button";
import WorkspaceOwnershipTransferPanel from "./WorkspaceOwnershipTransferPanel";

import type { Workspace } from "../../services/workspaceService";

interface Props {
  workspace: Workspace;
  currentUserId: string;
  disabled: boolean;
  initiallyExpanded?: boolean;
  onCompleted: () => Promise<void>;
}

export default function WorkspaceOwnershipTransferSection({
  workspace,
  currentUserId,
  disabled,
  initiallyExpanded = false,
  onCompleted,
}: Props) {
  const [expanded, setExpanded] = useState(initiallyExpanded);
  const [opened, setOpened] = useState(initiallyExpanded);

  if (!currentUserId) return null;

  return (
    <div className="workspace-ownership mt-3">
      <Button
        variant="outline"
        size="sm"
        disabled={disabled}
        className={expanded ? "workspace-card__action--active" : ""}
        aria-expanded={expanded}
        aria-controls={`workspace-ownership-${workspace.id}`}
        onClick={() => {
          setOpened(true);
          setExpanded((previous) => !previous);
        }}
      >
        {expanded
          ? "Hide ownership transfer"
          : "Ownership transfer"}
      </Button>

      <div
        id={`workspace-ownership-${workspace.id}`}
        hidden={!opened || !expanded}
      >
        {opened && (
          <WorkspaceOwnershipTransferPanel
            key={`${workspace.id}:${currentUserId}:${workspace.role}`}
            workspace={workspace}
            currentUserId={currentUserId}
            onCompleted={onCompleted}
          />
        )}
      </div>
    </div>
  );
}
