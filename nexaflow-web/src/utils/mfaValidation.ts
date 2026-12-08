import type { MfaLoginChallenge } from "../services/mfaTypes";

export function isMfaLoginChallenge(
  value: unknown,
  now = Date.now(),
): value is MfaLoginChallenge {
  if (typeof value !== "object" || value === null) {
    return false;
  }

  const candidate = value as Record<string, unknown>;

  if (
    candidate.requiresMfa !== true ||
    typeof candidate.challengeToken !== "string" ||
    !/^[A-Za-z0-9_-]{43}$/.test(candidate.challengeToken) ||
    typeof candidate.expiresAt !== "string"
  ) {
    return false;
  }

  const expiration = Date.parse(candidate.expiresAt);

  return (
    Number.isFinite(expiration) &&
    expiration > now
  );
}

export function normalizeAuthenticatorCode(
  value: string,
): string | null {
  return /^[0-9]{6}$/.test(value)
    ? value
    : null;
}

export function normalizeRecoveryCode(
  value: string,
): string | null {
  if (value.length > 64) {
    return null;
  }

  const normalized = value
    .trim()
    .replace(/-/g, "")
    .toUpperCase();

  return /^[0-9A-F]{32}$/.test(normalized)
    ? normalized
    : null;
}

export function normalizeMfaCode(
  value: string,
  useRecoveryCode: boolean,
): string | null {
  return useRecoveryCode
    ? normalizeRecoveryCode(value)
    : normalizeAuthenticatorCode(value);
}

export function validateRecoveryCodes(value: unknown): string[] {
  if (!Array.isArray(value) || value.length !== 10) {
    throw new Error("Invalid recovery-code response.");
  }

  const codes: string[] = [];

  for (const code of value) {
    if (
      typeof code !== "string" ||
      normalizeRecoveryCode(code) === null
    ) {
      throw new Error("Invalid recovery-code response.");
    }

    codes.push(code);
  }

  if (new Set(codes.map(normalizeRecoveryCode)).size !== 10) {
    throw new Error("Duplicate recovery codes.");
  }

  return codes;
}

export function validateMfaEnrollment(
  value: unknown,
  now = Date.now(),
): import("../services/mfaTypes").MfaEnrollment {
  if (typeof value !== "object" || value === null) {
    throw new Error("Invalid MFA enrollment response.");
  }

  const candidate = value as Record<string, unknown>;

  if (
    typeof candidate.key !== "string" ||
    !/^[A-Z2-7]{32}$/.test(candidate.key) ||
    typeof candidate.enrollmentUri !== "string" ||
    typeof candidate.expiresAt !== "string"
  ) {
    throw new Error("Invalid MFA enrollment response.");
  }

  const expiration = Date.parse(candidate.expiresAt);

  if (!Number.isFinite(expiration) || expiration <= now) {
    throw new Error("MFA enrollment has expired.");
  }

  const uri = new URL(candidate.enrollmentUri);

  if (
    uri.protocol !== "otpauth:" ||
    uri.hostname !== "totp" ||
    uri.searchParams.get("secret") !== candidate.key ||
    uri.searchParams.get("issuer") !== "NexaFlow" ||
    uri.searchParams.get("algorithm") !== "SHA1" ||
    uri.searchParams.get("digits") !== "6" ||
    uri.searchParams.get("period") !== "30"
  ) {
    throw new Error("Invalid authenticator configuration.");
  }

  return {
    key: candidate.key,
    enrollmentUri: candidate.enrollmentUri,
    expiresAt: candidate.expiresAt,
  };
}
