import { useState } from "react";

import Button from "../ui/Button";
import WorkspaceOwnershipTransferPanel from "./WorkspaceOwnershipTransferPanel";

import type { Workspace } from "../../services/workspaceService";

interface Props {
  workspace: Workspace;
  currentUserId: string;
  disabled: boolean;
  onCompleted: () => Promise<void>;
}

export default function WorkspaceOwnershipTransferSection({
  workspace,
  currentUserId,
  disabled,
  onCompleted,
}: Props) {
  const [expanded, setExpanded] = useState(false);
  const [opened, setOpened] = useState(false);

  if (!currentUserId) return null;

  return (
    <div className="mt-3">
      <Button
        variant="outline"
        size="sm"
        disabled={disabled}
        aria-expanded={expanded}
        onClick={() => {
          setOpened(true);
          setExpanded((previous) => !previous);
        }}
      >
        {expanded
          ? "Hide ownership transfer"
          : "Ownership transfer"}
      </Button>

      {opened && (
        <div hidden={!expanded}>
          <WorkspaceOwnershipTransferPanel
            key={`${workspace.id}:${currentUserId}:${workspace.role}`}
            workspace={workspace}
            currentUserId={currentUserId}
            onCompleted={onCompleted}
          />
        </div>
      )}
    </div>
  );
}
