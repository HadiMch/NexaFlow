import type {
  RegistrationVerification,
} from "../types/accountRegistration";

export const REGISTRATION_VERIFICATION_PATH =
  "/account/verify-registration";

export const REGISTRATION_PATH = "/register";

const GUID_PATTERN =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

const EMPTY_GUID = "00000000-0000-0000-0000-000000000000";

const TOKEN_PATTERN = /^[A-Za-z0-9_-]+$/;

function encodeBase64Url(value: string): string {
  return btoa(value)
    .replace(/\+/g, "-")
    .replace(/\//g, "_")
    .replace(/=+$/, "");
}

function decodeBase64Url(value: string): string {
  const base64 = value
    .replace(/-/g, "+")
    .replace(/_/g, "/");

  return atob(
    base64.padEnd(Math.ceil(base64.length / 4) * 4, "="),
  );
}

export function decodeRegistrationToken(
  encodedToken: string,
): string | null {
  if (
    encodedToken.length !== 58 ||
    !TOKEN_PATTERN.test(encodedToken)
  ) {
    return null;
  }

  try {
    const token = decodeBase64Url(encodedToken);

    if (
      token.length !== 43 ||
      !TOKEN_PATTERN.test(token) ||
      encodeBase64Url(token) !== encodedToken
    ) {
      return null;
    }

    const bytes = decodeBase64Url(token);

    if (
      bytes.length !== 32 ||
      encodeBase64Url(bytes) !== token
    ) {
      return null;
    }

    return token;
  } catch {
    return null;
  }
}

export function parseRegistrationVerification(
  fragment: string,
): RegistrationVerification | null {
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

  if (
    !GUID_PATTERN.test(requestId) ||
    requestId.toLowerCase() === EMPTY_GUID
  ) {
    return null;
  }

  const token = decodeRegistrationToken(tokens[0]);

  return token ? { requestId, token } : null;
}
