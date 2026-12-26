import { useCallback, useEffect, useState } from "react";

import {
  workspaceOwnershipTransferService,
} from "../../services/workspaceOwnershipTransferService";

import {
  captureOwnershipTransferScope,
  isOwnershipTransferScopeCurrent,
  type OwnershipTransferSessionScope,
} from "../../utils/ownershipTransferSessionScope";

import type {
  WorkspaceOwnershipTransfer,
} from "../../types/workspaceOwnershipTransfer";

type LoadState = {
  key: string;
  status: "loading" | "ready" | "error";
  transfer: WorkspaceOwnershipTransfer | null;
  scope: OwnershipTransferSessionScope;
};

export default function usePendingOwnershipTransfer(
  workspaceId: string,
  currentUserId: string,
) {
  const [revision, setRevision] = useState(0);

  const key = `${currentUserId}:${workspaceId}:${revision}`;

  const [state, setState] = useState<LoadState>(() => ({
    key,
    status: "loading",
    transfer: null,
    scope: captureOwnershipTransferScope(),
  }));

  useEffect(() => {
    const controller = new AbortController();
    const scope = captureOwnershipTransferScope();

    function isCurrent() {
      return (
        !controller.signal.aborted &&
        isOwnershipTransferScopeCurrent(scope)
      );
    }

    workspaceOwnershipTransferService
      .getPending(workspaceId, controller.signal)
      .then((transfer) => {
        if (!isCurrent()) return;

        if (
          transfer &&
          (transfer.workspaceId !== workspaceId ||
            (transfer.requestedByUserId !== currentUserId &&
              transfer.recipientUserId !== currentUserId))
        ) {
          setState({
            key, status: "error", transfer: null, scope,
          });
          return;
        }

        setState({
          key, status: "ready", transfer, scope,
        });
      })
      .catch(() => {
        if (!isCurrent()) return;

        setState({
          key, status: "error", transfer: null, scope,
        });
      });

    return () => controller.abort();
  }, [workspaceId, currentUserId, key]);

  const refresh = useCallback(() => {
    setRevision((previous) => previous + 1);
  }, []);

  const current =
    state.key === key &&
    isOwnershipTransferScopeCurrent(state.scope);

  return {
    transfer: current ? state.transfer : null,
    loading: !current || state.status === "loading",
    error: current && state.status === "error",
    ready: current && state.status === "ready",
    refresh,
  };
}
