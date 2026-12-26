const messages: Record<string, string> = {
  failed:
    "Google or Microsoft sign-in could not be completed. Please try again or use your email and password.",

  "not-linked":
    "This account isn't connected to NexaFlow yet. Sign in with your existing NexaFlow credentials, then link your Google or Microsoft account in Account Settings to use it for future sign-ins.",

  "locked-out":
    "This account is temporarily locked. Please wait before trying again.",

  "mfa-required":
    "Additional verification is required. Please sign in again to complete verification.",
};

export function getExternalAuthenticationError(
  search: string,
): string | null {
  const result = new URLSearchParams(search).get(
    "externalAuthentication",
  );

  if (!result || result === "mfa-required") {
    return null;
  }

  return (
    messages[result] ??
    "External sign-in could not be completed. Please try again or use your email and password."
  );
}