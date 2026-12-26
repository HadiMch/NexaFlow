import { isValidAccountSessionId } from "./apiSecurity/accountSessionSelection";
import type { RememberedAccountSession } from "./authService";

export function validateRememberedSessions(
  value: unknown,
): RememberedAccountSession[] {
  if (!Array.isArray(value) || value.length > 5) {
    throw new Error("Invalid remembered account response.");
  }

  const seen = new Set<string>();

  return value.map((item: unknown) => {
    if (
      typeof item !== "object" ||
      item === null ||
      !("sessionId" in item) ||
      !isValidAccountSessionId(item.sessionId) ||
      !("email" in item) ||
      typeof item.email !== "string" ||
      !item.email.trim() ||
      !("expiresAt" in item) ||
      typeof item.expiresAt !== "string" ||
      !Number.isFinite(Date.parse(item.expiresAt)) ||
      seen.has(item.sessionId)
    ) {
      throw new Error("Invalid remembered account entry.");
    }

    seen.add(item.sessionId);

    return {
      sessionId: item.sessionId,
      email: item.email,
      expiresAt: item.expiresAt,
    };
  });
}
