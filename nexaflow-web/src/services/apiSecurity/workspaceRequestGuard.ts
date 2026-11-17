import type { InternalAxiosRequestConfig } from "axios";

import { getWorkspaceId, getWorkspaceRevision } from "../workspaceSelection";

interface WorkspaceSnapshot {
  workspaceId: string;
  revision: number;
}

export class StaleWorkspaceRequestError extends Error {
  constructor() {
    super("The active workspace changed during this request.");

    this.name = "StaleWorkspaceRequestError";
  }
}

const requestWorkspaces = new WeakMap<
  InternalAxiosRequestConfig,
  WorkspaceSnapshot
>();

export function captureWorkspace(): WorkspaceSnapshot {
  const workspaceId = getWorkspaceId();

  if (!workspaceId) {
    throw new Error("An active workspace is required.");
  }

  return {
    workspaceId,
    revision: getWorkspaceRevision(),
  };
}

export function assertWorkspaceCurrent(snapshot: WorkspaceSnapshot): void {
  if (
    getWorkspaceRevision() !== snapshot.revision ||
    getWorkspaceId() !== snapshot.workspaceId
  ) {
    throw new StaleWorkspaceRequestError();
  }
}

export function registerWorkspaceRequest(
  config: InternalAxiosRequestConfig,
  snapshot: WorkspaceSnapshot,
): void {
  requestWorkspaces.set(config, snapshot);
}

export function hasWorkspaceChanged(
  config: InternalAxiosRequestConfig,
): boolean {
  const snapshot = requestWorkspaces.get(config);

  if (!snapshot) {
    return false;
  }

  return (
    getWorkspaceRevision() !== snapshot.revision ||
    getWorkspaceId() !== snapshot.workspaceId
  );
}
