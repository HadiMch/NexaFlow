import { saveWorkspacePreference } from "./workspacePreferenceService";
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
    return localStorage.getItem(storageKey(userId));
  } catch {
    return null;
  }
}

function savePreference(userId: string, workspaceId: string): void {
  try {
    localStorage.setItem(storageKey(userId), workspaceId);
  } catch {
    // In-memory selection remains available.
  }
}

export function getWorkspaceRevision(): number {
  return workspaceRevision;
}

export function initializeWorkspace(user: AuthenticatedUser): string | null {
  const candidates = [
    activeUserId === user.id ? activeWorkspaceId : null,
    user.preferredWorkspaceId,
    readPreference(user.id),
  ];

  const preferredId = candidates.find((id) =>
    user.workspaces.some((workspace) => workspace.id === id),
  );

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

  if (nextWorkspaceId !== null) {
    savePreference(user.id, nextWorkspaceId);
  } else {
    try {
      localStorage.removeItem(storageKey(user.id));
    } catch {
      // Storage may be unavailable.
    }
  }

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
    // Invalidate pending requests, including on logout.
  workspaceRevision += 1;
  activeUserId = null;
  activeWorkspaceId = null;
}


let preferenceSaving = false;

export async function selectWorkspaceAndPersist(
  user: AuthenticatedUser,
  workspaceId: string,
): Promise<void> {
  if (preferenceSaving) {
    throw new Error("A workspace switch is already in progress.");
  }

  if (
    activeUserId !== user.id ||
    !user.workspaces.some((workspace) => workspace.id === workspaceId)
  ) {
    throw new Error("Workspace is not available.");
  }

  const revision = getWorkspaceRevision();

  preferenceSaving = true;

  try {
    await saveWorkspacePreference(workspaceId);

    if (
      activeUserId !== user.id ||
      getWorkspaceRevision() !== revision
    ) {
      throw new Error("Workspace session changed.");
    }

    selectWorkspace(user, workspaceId);
  } finally {
    preferenceSaving = false;
  }
}