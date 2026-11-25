import axios from "axios";

export function getPasswordChangeError(requestError: unknown): string {
  if (!axios.isAxiosError(requestError)) {
    return (
      "Unable to confirm the password change. " +
      "Please verify before retrying."
    );
  }

  switch (requestError.response?.status) {
    case 400:
      return (
        "Check your current password and ensure " +
        "the new password meets all requirements."
      );

    case 401:
      return "Your session has expired. Please sign in again.";

    case 403:
      return "The password change was not authorized.";

    case 409:
      return "Your account was modified. Please try again.";

    case 429:
      return "Too many password change attempts. " + "Please try again later.";

    default:
      return (
        "Unable to confirm the password change. " +
        "If the request reached the server, your password " +
        "may already have changed. Verify before retrying."
      );
  }
}
