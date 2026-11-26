import axios from "axios";

export function getEmailChangeRequestError(error: unknown): string {
  if (!axios.isAxiosError(error)) {
    return "Unable to request an email change. Please try again.";
  }

  switch (error.response?.status) {
    case 400:
      return "Check your new email address and current password.";

    case 401:
      return "Your session has expired. Please sign in again.";

    case 403:
      return "The email change request was not authorized.";

    case 409:
      return (
        "The requested email is unavailable or your account " +
        "was modified. Please try again."
      );

    case 429:
      return "Too many email change attempts. Please try again later.";

    case 503:
      return "Unable to send the verification email. Please try again later.";

    default:
      return (
        "Unable to confirm whether the request succeeded. " +
        "Check your inbox before retrying."
      );
  }
}

export function getEmailChangeConfirmationError(error: unknown): string {
  if (!axios.isAxiosError(error)) {
    return "Unable to confirm the email change. Please verify before retrying.";
  }

  switch (error.response?.status) {
    case 400:
      return "The verification link is invalid or has expired.";

    case 401:
      return "Please sign in to the account that requested the email change.";

    case 403:
      return "The email change confirmation was not authorized.";

    case 409:
      return (
        "The requested email is unavailable or your account " +
        "was modified. Please request a new verification link."
      );

    case 429:
      return "Too many verification attempts. Please try again later.";

    default:
      return (
        "Unable to confirm whether your email was changed. " +
        "Verify your account before retrying."
      );
  }
}
