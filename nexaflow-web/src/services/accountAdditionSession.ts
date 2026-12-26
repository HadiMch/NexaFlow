import {
  isValidAccountSessionId,
} from "./apiSecurity/accountSessionSelection";

const STORAGE_KEY = "nexaflow-account-addition-v1";
let previousSessionId: string | null = null;

export function beginAccountAddition(sessionId: string): void {
  if (!isValidAccountSessionId(sessionId)) {
    throw new Error("Invalid previous account session.");
  }

  additionLoginReached = false;

  try {
    sessionStorage.removeItem(
      "nexaflow-account-addition-login-reached",
    );
  } catch {
    // In-memory fallback.
  }

  previousSessionId = sessionId;

  try {
    sessionStorage.setItem(STORAGE_KEY, sessionId);
  } catch {
    // In-memory fallback.
  }
}

export function getPreviousAccountSession(): string | null {
  if (previousSessionId) return previousSessionId;

  try {
    const stored = sessionStorage.getItem(STORAGE_KEY);

    if (isValidAccountSessionId(stored)) {
      previousSessionId = stored;
      return stored;
    }

    sessionStorage.removeItem(STORAGE_KEY);
  } catch {
    // Storage is unavailable.
  }

  return null;
}

export function clearAccountAddition(): void {
  previousSessionId = null;
  additionLoginReached = false;

  try {
    sessionStorage.removeItem(
      "nexaflow-account-addition-login-reached",
    );
  } catch {
    // In-memory state is already cleared.
  }

  try {
    sessionStorage.removeItem(STORAGE_KEY);
  } catch {
    // In-memory state is already cleared.
  }
}

let additionLoginReached = false;

export function markAccountAdditionLoginReached(): void {
  if (!getPreviousAccountSession()) return;

  additionLoginReached = true;

  try {
    sessionStorage.setItem(
      "nexaflow-account-addition-login-reached",
      "true",
    );
  } catch {
    // In-memory fallback.
  }
}

export function hasAccountAdditionReachedLogin(): boolean {
  if (additionLoginReached) return true;

  try {
    return sessionStorage.getItem(
      "nexaflow-account-addition-login-reached",
    ) === "true";
  } catch {
    return false;
  }
}