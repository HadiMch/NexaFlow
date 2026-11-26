import type { AuthStatus } from "../context/AuthContext";

export function shouldClearVerificationOnAuthTransition(
  previousUserId: string | null,
  status: AuthStatus,
  currentUserId: string | null,
): boolean {
  if (!previousUserId) {
    return false;
  }

  if (status === "anonymous") {
    return true;
  }

  return (
    status === "authenticated" &&
    previousUserId !== currentUserId
  );
}
