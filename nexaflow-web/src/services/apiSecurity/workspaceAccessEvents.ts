type WorkspaceAccessDeniedListener = () => void;

const listeners = new Set<WorkspaceAccessDeniedListener>();

export function onWorkspaceAccessDenied(
  listener: WorkspaceAccessDeniedListener,
): () => void {
  listeners.add(listener);

  return () => {
    listeners.delete(listener);
  };
}

export function notifyWorkspaceAccessDenied(): void {
  for (const listener of listeners) {
    listener();
  }
}
