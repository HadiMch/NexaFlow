export const ACCOUNT_SESSION_HEADER = "X-Account-Session";

const STORAGE_KEY = "nexaflow-account-session-v1";
const SESSION_PATTERN = /^[0-9a-f]{32}$/;
const EMPTY_SESSION = "00000000000000000000000000000000";

let selectedSession: string | null = null;
let initialized = false;
let selectionRevision = 0;

export function isValidAccountSessionId(
  value: unknown,
): value is string {
  return (
    typeof value === "string" &&
    SESSION_PATTERN.test(value) &&
    value !== EMPTY_SESSION
  );
}

function consumeExternalSessionHandoff(): void {
  if (typeof window === "undefined") return;

  const match =
    /^#nexaflow-session=([0-9a-f]{32})$/.exec(
      window.location.hash
    );

  if (!match || !isValidAccountSessionId(match[1])) {
    return;
  }

  selectedSession = match[1];
  initialized = true;
  selectionRevision += 1;

  try {
    sessionStorage.setItem(STORAGE_KEY, selectedSession);
  } catch {
    // In-memory selection remains available.
  }

  try {
    window.history.replaceState(
      window.history.state,
      "",
      `${window.location.pathname}${window.location.search}`,
    );
  } catch {
    // Session selection is already established.
  }
}

export function getSelectedAccountSession(): string | null {
  if (!initialized) {
    consumeExternalSessionHandoff();

    if (!initialized) {
      initialized = true;

      try {
        const stored = sessionStorage.getItem(STORAGE_KEY);

        if (isValidAccountSessionId(stored)) {
          selectedSession = stored;
        } else {
          sessionStorage.removeItem(STORAGE_KEY);
        }
      } catch {
        // Continue with in-memory selection.
      }
    }
  }

  return selectedSession;
}

export function selectAccountSession(sessionId: string): void {
  if (!isValidAccountSessionId(sessionId)) {
    throw new Error("Invalid account session identifier.");
  }

  initialized = true;
  if (selectedSession !== sessionId) {
    selectionRevision += 1;
  }

  selectedSession = sessionId;

  try {
    sessionStorage.setItem(STORAGE_KEY, sessionId);
  } catch {
    // In-memory selection remains available.
  }
}

export function clearAccountSession(): void {
  initialized = true;
  if (selectedSession !== null) {
    selectionRevision += 1;
  }

  selectedSession = null;

  try {
    sessionStorage.removeItem(STORAGE_KEY);
  } catch {
    // Local in-memory selection is already cleared.
  }
}


export function captureAccountSessionRevision(): number {
  getSelectedAccountSession();
  return selectionRevision;
}