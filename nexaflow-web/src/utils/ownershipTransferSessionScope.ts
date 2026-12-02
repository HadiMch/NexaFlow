import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
} from "../services/apiSecurity/sessionEvents";

import {
  captureAccountSessionRevision,
} from "../services/apiSecurity/accountSessionSelection";

export interface OwnershipTransferSessionScope {
  generation: number;
  accountRevision: number;
}

export function captureOwnershipTransferScope(): OwnershipTransferSessionScope {
  return {
    generation: captureSessionGeneration(),
    accountRevision: captureAccountSessionRevision(),
  };
}

export function isOwnershipTransferScopeCurrent(
  scope: OwnershipTransferSessionScope,
): boolean {
  return (
    isCurrentSessionGeneration(scope.generation) &&
    scope.accountRevision === captureAccountSessionRevision()
  );
}
