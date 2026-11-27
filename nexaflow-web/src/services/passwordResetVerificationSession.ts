import type {
  PasswordResetVerification,
} from "../types/passwordRecovery";

import {
  PASSWORD_RESET_VERIFICATION_PATH,
  parsePasswordResetVerification,
} from "../utils/passwordResetVerification";

let pendingVerification: PasswordResetVerification | null = null;
let revision = 0;

const listeners = new Set<() => void>();

function updateVerification(
  verification: PasswordResetVerification | null,
): void {
  if (
    pendingVerification?.requestId === verification?.requestId &&
    pendingVerification?.token === verification?.token
  ) {
    return;
  }

  pendingVerification = verification;
  revision += 1;

  for (const listener of listeners) {
    listener();
  }
}

export function capturePasswordResetVerification(
  browser: Window = window,
): void {
  if (browser.location.pathname !== PASSWORD_RESET_VERIFICATION_PATH) {
    return;
  }

  const { hash, search } = browser.location;

  if (!hash && !search) {
    return;
  }

  const verification = search
    ? null
    : parsePasswordResetVerification(hash);

  browser.history.replaceState(
    browser.history.state,
    "",
    browser.location.pathname,
  );

  updateVerification(verification);
}

export function getPasswordResetVerification():
  PasswordResetVerification | null {
  return pendingVerification ? { ...pendingVerification } : null;
}

export function clearPasswordResetVerification(
  expected?: PasswordResetVerification,
): void {
  if (
    expected &&
    (
      pendingVerification?.requestId !== expected.requestId ||
      pendingVerification?.token !== expected.token
    )
  ) {
    return;
  }

  updateVerification(null);
}

export function getPasswordResetVerificationRevision(): number {
  return revision;
}

export function subscribeToPasswordResetVerification(
  listener: () => void,
): () => void {
  listeners.add(listener);

  return () => {
    listeners.delete(listener);
  };
}
