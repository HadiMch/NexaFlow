import WorkspaceOwnershipTransferOwnerForm from "./WorkspaceOwnershipTransferOwnerForm";
import WorkspaceOwnershipTransferResponseForm from "./WorkspaceOwnershipTransferResponseForm";
import WorkspacePendingOwnershipTransfer from "./WorkspacePendingOwnershipTransfer";

import type { Workspace } from "../../services/workspaceService";
import type { WorkspaceOwnershipTransfer } from "../../types/workspaceOwnershipTransfer";
import type { OwnershipTransferAction } from "../../types/workspaceOwnershipTransferAction";

interface Props {
  workspace: Workspace;
  currentUserId: string;
  transfer: WorkspaceOwnershipTransfer | null;
  submitting: boolean;
  execute: (action: OwnershipTransferAction) => Promise<boolean>;
}

export default function WorkspaceOwnershipTransferContent({
  workspace,
  currentUserId,
  transfer,
  submitting,
  execute,
}: Props) {
  if (workspace.role === "Owner") {
    if (transfer) {
      return (
        <WorkspacePendingOwnershipTransfer
          key={transfer.id}
          transfer={transfer}
          submitting={submitting}
          onCancel={() => execute({
            type: "cancel",
            transferId: transfer.id,
          })}
        />
      );
    }

    return (
      <WorkspaceOwnershipTransferOwnerForm
        workspaceId={workspace.id}
        currentUserId={currentUserId}
        submitting={submitting}
        onSubmit={(recipientUserId, password) => execute({
          type: "issue",
          recipientUserId,
          password,
        })}
      />
    );
  }

  if (
    transfer &&
    transfer.recipientUserId === currentUserId &&
    transfer.requestedByUserId !== currentUserId &&
    !transfer.isExpired &&
    (workspace.role === "Member" || workspace.role === "Admin")
  ) {
    return (
      <WorkspaceOwnershipTransferResponseForm
        key={transfer.id}
        workspaceName={workspace.name}
        submitting={submitting}
        onAccept={(password) => execute({
          type: "accept",
          transferId: transfer.id,
          password,
        })}
        onDecline={() => execute({
          type: "decline",
          transferId: transfer.id,
        })}
      />
    );
  }

  return (
    <p className="nf-text-muted text-sm">
      No incoming ownership transfer is available.
    </p>
  );
}
