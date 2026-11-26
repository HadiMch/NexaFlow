import type { ConfirmEmailChangeRequest } from "../types/account";

export const MAX_VERIFICATION_TOKEN_LENGTH = 4096;

const REQUEST_ID_PATTERN =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

const EMPTY_REQUEST_ID =
  "00000000-0000-0000-0000-000000000000";

const TOKEN_PATTERN = /^[A-Za-z0-9_-]+$/;

export function parseEmailChangeVerification(
  fragment: string,
): ConfirmEmailChangeRequest | null {
  if (!fragment.startsWith("#")) {
    return null;
  }

  if (fragment.length > 8192) {
    return null;
  }

  const parameters = new URLSearchParams(fragment.slice(1));

  if (
    parameters.getAll("requestId").length !== 1 ||
    parameters.getAll("token").length !== 1
  ) {
    return null;
  }

  const requestId = parameters.get("requestId");
  const token = parameters.get("token");

  if (
    !requestId ||
    !REQUEST_ID_PATTERN.test(requestId) ||
    requestId === EMPTY_REQUEST_ID ||
    !token ||
    token.length > MAX_VERIFICATION_TOKEN_LENGTH ||
    !TOKEN_PATTERN.test(token)
  ) {
    return null;
  }

  return {
    requestId,
    token,
  };
}

export const EMAIL_CHANGE_VERIFICATION_PATH =
  "/account/confirm-email-change";
