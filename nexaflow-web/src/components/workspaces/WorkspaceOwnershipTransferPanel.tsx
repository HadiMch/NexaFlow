import { ShieldCheck } from "lucide-react";

import Button from "../ui/Button";
import WorkspaceOwnershipTransferContent from "./WorkspaceOwnershipTransferContent";

import usePendingOwnershipTransfer from "./usePendingOwnershipTransfer";
import useOwnershipTransferAction from "./useOwnershipTransferAction";

import type { Workspace } from "../../services/workspaceService";

interface Props {
  workspace: Workspace;
  currentUserId: string;
  onCompleted: () => Promise<void>;
}

export default function WorkspaceOwnershipTransferPanel({
  workspace,
  currentUserId,
  onCompleted,
}: Props) {
  const pending = usePendingOwnershipTransfer(
    workspace.id,
    currentUserId,
  );

  const action = useOwnershipTransferAction(
    workspace.id,
    currentUserId,
    pending.refresh,
    onCompleted,
  );

  return (
    <section
      aria-label="Workspace ownership transfer"
      className="workspace-ownership-panel mt-4 space-y-3 border-t pt-4"
      style={{ borderColor: "var(--nf-border)" }}
    >
      <div className="flex items-center justify-between gap-3">
        <h4 className="nf-text-primary flex items-center gap-2 text-sm font-semibold">
          <ShieldCheck size={18} aria-hidden="true" />
          Ownership transfer
        </h4>

        <Button
          variant="outline"
          size="sm"
          disabled={pending.loading || action.submitting || Boolean(action.success && action.error)}
          onClick={pending.refresh}
        >
          Refresh transfer
        </Button>
      </div>

      {action.error && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {action.error}
        </p>
      )}

      {action.success && (
        <p role="status" className="text-sm text-emerald-600 dark:text-emerald-400">
          {action.success}
        </p>
      )}

      {action.success && action.error ? (
        <p className="nf-text-secondary text-sm">
          Refresh the page to synchronize your workspace permissions.
        </p>
      ) : action.submitting ? (
        <p role="status">Processing ownership operation...</p>
      ) : pending.loading ? (
        <p role="status">Loading ownership transfer...</p>
      ) : pending.error ? (
        <p role="alert">Unable to load ownership transfer.</p>
      ) : pending.ready ? (
        <WorkspaceOwnershipTransferContent
          workspace={workspace}
          currentUserId={currentUserId}
          transfer={pending.transfer}
          submitting={action.submitting}
          execute={action.execute}
        />
      ) : null}
    </section>
  );
}
