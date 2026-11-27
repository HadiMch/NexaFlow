import type {
  PasswordResetVerification,
} from "../types/passwordRecovery";

export const PASSWORD_RESET_VERIFICATION_PATH =
  "/account/reset-password";

export const FORGOT_PASSWORD_PATH = "/forgot-password";

const GUID_PATTERN =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

const EMPTY_GUID = "00000000-0000-0000-0000-000000000000";

const TOKEN_PATTERN = /^[A-Za-z0-9_-]+$/;

export function parsePasswordResetVerification(
  fragment: string,
): PasswordResetVerification | null {
  if (!fragment.startsWith("#") || fragment.length > 8192) {
    return null;
  }

  const parameters = new URLSearchParams(fragment.slice(1));

  const requestIds = parameters.getAll("requestId");
  const tokens = parameters.getAll("token");

  if (
    parameters.size !== 2 ||
    requestIds.length !== 1 ||
    tokens.length !== 1
  ) {
    return null;
  }

  const requestId = requestIds[0];
  const token = tokens[0];

  if (
    !GUID_PATTERN.test(requestId) ||
    requestId.toLowerCase() === EMPTY_GUID ||
    token.length === 0 ||
    token.length > 4096 ||
    !TOKEN_PATTERN.test(token)
  ) {
    return null;
  }

  return {
    requestId,
    token,
  };
}
