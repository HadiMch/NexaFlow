import {
  isValidAccountSessionId,
} from "./apiSecurity/accountSessionSelection";

const STORAGE_KEY = "nexaflow-account-history-v1";
const MAXIMUM_ENTRIES = 10;

let history: string[] = [];
let initialized = false;

function readHistory(): string[] {
  if (!initialized) {
    initialized = true;

    try {
      const stored: unknown = JSON.parse(
        sessionStorage.getItem(STORAGE_KEY) ?? "[]",
      );

      if (Array.isArray(stored)) {
        history = [...new Set(
          stored.filter(isValidAccountSessionId),
        )].slice(0, MAXIMUM_ENTRIES);
      }
    } catch {
      history = [];
    }
  }

  return [...history];
}

function saveHistory(entries: string[]): void {
  initialized = true;
  history = entries.slice(0, MAXIMUM_ENTRIES);

  try {
    sessionStorage.setItem(
      STORAGE_KEY,
      JSON.stringify(history),
    );
  } catch {
    // In-memory fallback.
  }
}

export function rememberAccountSelection(sessionId: string): void {
  if (!isValidAccountSessionId(sessionId)) return;

  saveHistory([
    sessionId,
    ...readHistory().filter((id) => id !== sessionId),
  ]);
}

export function forgetAccountSelection(sessionId: string): void {
  saveHistory(
    readHistory().filter((id) => id !== sessionId),
  );
}

export function getPreviousAccountSelections(
  excludedSessionId: string,
): string[] {
  return readHistory().filter(
    (id) => id !== excludedSessionId,
  );
}

export function clearAccountHistory(): void {
  saveHistory([]);
}
