import axios from "axios";

export function getPasswordResetRequestError(error: unknown): string {
  const status = axios.isAxiosError(error)
    ? error.response?.status
    : undefined;

  switch (status) {
    case 400:
      return "Check your email address and try again.";

    case 429:
      return "Too many recovery requests. Please try again later.";

    case 503:
      return "Password recovery is temporarily unavailable. Please try again later.";

    default:
      return "Unable to confirm your request. Check your email before retrying.";
  }
}

export function getPasswordResetConfirmationError(error: unknown): string {
  const status = axios.isAxiosError(error)
    ? error.response?.status
    : undefined;

  switch (status) {
    case 400:
      return (
        "The verification may be invalid or expired, " +
        "or the password does not meet the requirements."
      );

    case 409:
      return "The account was modified. Request a new recovery link if necessary.";

    case 429:
      return "Too many verification attempts. Please try again later.";

    default:
      return (
        "Unable to confirm the password reset. " +
        "Your password may already have changed. Verify before retrying."
      );
  }
}
