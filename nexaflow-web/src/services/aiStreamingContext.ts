import {
  captureAccountSessionRevision,
} from "./apiSecurity/accountSessionSelection";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
} from "./apiSecurity/sessionEvents";

import {
  captureWorkspace,
  assertWorkspaceCurrent,
} from "./apiSecurity/workspaceRequestGuard";

export function captureAiStreamingContext() {
  const sessionGeneration = captureSessionGeneration();
  const sessionRevision = captureAccountSessionRevision();
  const workspace = captureWorkspace();

  return {
    assertCurrent() {
      if (
        !isCurrentSessionGeneration(sessionGeneration) ||
        captureAccountSessionRevision() !== sessionRevision
      ) {
        throw new DOMException(
          "The authentication session changed.",
          "AbortError",
        );
      }

      assertWorkspaceCurrent(workspace);
    },
  };
}
