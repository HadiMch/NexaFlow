import { act } from "@testing-library/react";

export const CURRENT_EMAIL = "current@example.com";
export const NEW_EMAIL = "new@example.com";
export const CURRENT_PASSWORD = "SyntheticPassword!2026";

export const REQUEST_RESPONSE = {
  message: "Verification email sent.",
  expiresAt: "2026-11-26T18:45:00Z",
};

interface EmailChangeFields {
  setNewEmail: (value: string) => void;
  setCurrentPassword: (value: string) => void;
}

export function fillEmailChangeFields(fields: EmailChangeFields) {
  act(() => {
    fields.setNewEmail(NEW_EMAIL);
    fields.setCurrentPassword(CURRENT_PASSWORD);
  });
}

export function createDeferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;

  const promise = new Promise<T>((resolvePromise, rejectPromise) => {
    resolve = resolvePromise;
    reject = rejectPromise;
  });

  return { promise, resolve, reject };
}
