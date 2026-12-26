import type {
  WorkspaceInvitationCredentials,
} from "../types/workspaceInvitation";

import {
  parseWorkspaceInvitationFragment,
} from "../utils/workspaceInvitationVerification";

export const WORKSPACE_INVITATION_PATH =
  "/workspaces/invitation";

let pending: WorkspaceInvitationCredentials | null = null;
let revision = 0;

const listeners = new Set<() => void>();

function update(
  credentials: WorkspaceInvitationCredentials | null,
): void {
  if (
    pending?.invitationId === credentials?.invitationId &&
    pending?.token === credentials?.token
  ) {
    return;
  }

  pending = credentials;
  revision += 1;

  for (const listener of listeners) {
    listener();
  }
}

export function captureWorkspaceInvitation(
  browser: Window = window,
): void {
  if (browser.location.pathname !== WORKSPACE_INVITATION_PATH) {
    return;
  }

  const { hash, search } = browser.location;

  if (!hash && !search) {
    return;
  }

  const credentials = search
    ? null
    : parseWorkspaceInvitationFragment(hash);

  browser.history.replaceState(
    browser.history.state,
    "",
    WORKSPACE_INVITATION_PATH,
  );

  update(credentials);
}

export function getWorkspaceInvitation():
  WorkspaceInvitationCredentials | null {
  return pending ? { ...pending } : null;
}

export function clearWorkspaceInvitation(
  expected?: WorkspaceInvitationCredentials,
): void {
  if (
    expected &&
    (
      pending?.invitationId !== expected.invitationId ||
      pending?.token !== expected.token
    )
  ) {
    return;
  }

  update(null);
}

export function getWorkspaceInvitationRevision(): number {
  return revision;
}

export function subscribeToWorkspaceInvitation(
  listener: () => void,
): () => void {
  listeners.add(listener);

  return () => {
    listeners.delete(listener);
  };
}
