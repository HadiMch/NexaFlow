type SessionExpiredListener = () => void;

const sessionExpiredListeners = new Set<SessionExpiredListener>();

export function onSessionExpired(listener: SessionExpiredListener): () => void {
  sessionExpiredListeners.add(listener);

  return () => {
    sessionExpiredListeners.delete(listener);
  };
}

export function notifySessionExpired(): void {
  for (const listener of sessionExpiredListeners) {
    listener();
  }
}

export function isAuthenticationEndpoint(url: string | undefined): boolean {
  const path = new URL(url ?? "", "https://nexaflow.invalid").pathname;

  return path === "/auth" || path.startsWith("/auth/");
}
