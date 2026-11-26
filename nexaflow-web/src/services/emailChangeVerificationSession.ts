import type { ConfirmEmailChangeRequest } from "../types/account";

import {
  EMAIL_CHANGE_VERIFICATION_PATH,
  parseEmailChangeVerification,
} from "../utils/emailChangeVerification";

let pendingVerification: ConfirmEmailChangeRequest | null = null;

let revision = 0;

const listeners = new Set<() => void>();

function updateVerification(
  verification: ConfirmEmailChangeRequest | null,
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

export function subscribeToEmailChangeVerification(
  listener: () => void,
): () => void {
  listeners.add(listener);

  return () => {
    listeners.delete(listener);
  };
}

export function getEmailChangeVerificationRevision(): number {
  return revision;
}

export function captureEmailChangeVerification(
  browser: Window = window,
): void {
  if (
    browser.location.pathname !== EMAIL_CHANGE_VERIFICATION_PATH ||
    !browser.location.hash
  ) {
    return;
  }

  const verification = parseEmailChangeVerification(
    browser.location.hash,
  );

  browser.history.replaceState(
    browser.history.state,
    "",
    browser.location.pathname,
  );

  updateVerification(verification);
}

export function getEmailChangeVerification():
  ConfirmEmailChangeRequest | null {
  return pendingVerification
    ? { ...pendingVerification }
    : null;
}

export function clearEmailChangeVerification(
  expected?: ConfirmEmailChangeRequest,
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
