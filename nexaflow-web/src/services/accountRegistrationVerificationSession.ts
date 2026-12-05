import type {
  RegistrationVerification,
} from "../types/accountRegistration";

import {
  REGISTRATION_VERIFICATION_PATH,
  parseRegistrationVerification,
} from "../utils/accountRegistrationVerification";

let pendingVerification: RegistrationVerification | null = null;
let revision = 0;

const listeners = new Set<() => void>();

function updateVerification(
  verification: RegistrationVerification | null,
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

export function captureRegistrationVerification(
  browser: Window = window,
): void {
  if (browser.location.pathname !== REGISTRATION_VERIFICATION_PATH) {
    return;
  }

  const { hash, search } = browser.location;

  if (!hash && !search) {
    return;
  }

  const verification = search
    ? null
    : parseRegistrationVerification(hash);

  browser.history.replaceState(
    browser.history.state,
    "",
    browser.location.pathname,
  );

  updateVerification(verification);
}

export function getRegistrationVerification():
  RegistrationVerification | null {
  return pendingVerification ? { ...pendingVerification } : null;
}

export function clearRegistrationVerification(
  expected?: RegistrationVerification,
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

export function getRegistrationVerificationRevision(): number {
  return revision;
}

export function subscribeToRegistrationVerification(
  listener: () => void,
): () => void {
  listeners.add(listener);

  return () => {
    listeners.delete(listener);
  };
}
