import { broadcastOwnershipChange } from "./workspaceOwnershipBroadcast";
import {
  workspaceOwnershipTransferService as service,
} from "./workspaceOwnershipTransferService";

import type {
  OwnershipTransferAction,
} from "../types/workspaceOwnershipTransferAction";

export async function executeOwnershipTransferAction(
  workspaceId: string,
  action: OwnershipTransferAction,
): Promise<void> {
  switch (action.type) {
    case "issue":
      await service.issue(
        workspaceId,
        action.recipientUserId,
        action.password,
      );
      return;

    case "accept":
      await service.accept(
        action.transferId,
        action.password,
      );
      broadcastOwnershipChange();
      return;

    case "decline":
      await service.decline(action.transferId);
      return;

    case "cancel":
      await service.cancel(workspaceId, action.transferId);
      return;
  }
}
