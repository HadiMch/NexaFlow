import type { AuthenticatedUser } from "./authService";

const STORAGE_PREFIX = "nexaflow-workspace:";

let activeUserId: string | null = null;
let activeWorkspaceId: string | null = null;
let workspaceRevision = 0;

function storageKey(userId: string): string {
  return `${STORAGE_PREFIX}${userId}`;
}

function readPreference(userId: string): string | null {
  try {
    return sessionStorage.getItem(storageKey(userId));
  } catch {
    return null;
  }
}

function savePreference(userId: string, workspaceId: string): void {
  try {
    sessionStorage.setItem(storageKey(userId), workspaceId);
  } catch {
    // In-memory selection remains available.
  }
}

export function getWorkspaceRevision(): number {
  return workspaceRevision;
}

export function initializeWorkspace(user: AuthenticatedUser): string | null {
  const preferredId = readPreference(user.id);

  const preferred = user.workspaces.find(
    (workspace) => workspace.id === preferredId,
  );

  const selected = preferred ?? user.workspaces[0];
  const nextWorkspaceId = selected?.id ?? null;

  if (activeUserId !== user.id || activeWorkspaceId !== nextWorkspaceId) {
    workspaceRevision += 1;
  }

  activeUserId = user.id;
  activeWorkspaceId = nextWorkspaceId;

  return activeWorkspaceId;
}

export function selectWorkspace(
  user: AuthenticatedUser,
  workspaceId: string,
): void {
  if (activeUserId !== user.id) {
    throw new Error("Workspace session mismatch.");
  }

  const authorized = user.workspaces.some(
    (workspace) => workspace.id === workspaceId,
  );

  if (!authorized) {
    throw new Error("Workspace is not available to this user.");
  }

  if (activeWorkspaceId !== workspaceId) {
    workspaceRevision += 1;
    activeWorkspaceId = workspaceId;
  }

  savePreference(user.id, workspaceId);
}

export function getWorkspaceId(): string | null {
  return activeWorkspaceId;
}

export function clearWorkspace(): void {
  if (activeUserId !== null) {
    try {
      sessionStorage.removeItem(storageKey(activeUserId));
    } catch {
      // Continue clearing the in-memory state.
    }
  }

  // Invalidate pending requests, including on logout.
  workspaceRevision += 1;
  activeUserId = null;
  activeWorkspaceId = null;
}
