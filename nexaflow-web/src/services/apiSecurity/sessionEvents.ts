type SessionExpiredListener = () => void;

const sessionExpiredListeners = new Set<SessionExpiredListener>();

let sessionExpired = false;
let sessionGeneration = 0;

export function onSessionExpired(listener: SessionExpiredListener): () => void {
  sessionExpiredListeners.add(listener);

  return () => {
    sessionExpiredListeners.delete(listener);
  };
}

export function notifySessionExpired(): void {
  if (sessionExpired) {
    return;
  }

  sessionExpired = true;

  for (const listener of sessionExpiredListeners) {
    listener();
  }
}

export function resetSessionExpiration(): void {
  sessionExpired = false;
  sessionGeneration += 1;
}

export function invalidateSessionGeneration(): void {
  sessionExpired = true;
  sessionGeneration += 1;
}

export function captureSessionGeneration(): number {
  return sessionGeneration;
}

export function isCurrentSessionGeneration(generation: number): boolean {
  return generation === sessionGeneration;
}

export function isAuthenticationEndpoint(url: string | undefined): boolean {
  const path = new URL(url ?? "", "https://nexaflow.invalid").pathname;

  return path === "/auth" || path.startsWith("/auth/");
}
