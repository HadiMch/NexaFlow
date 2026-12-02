import axios from "axios";

export function getOwnershipTransferError(error: unknown): string {
  const status = axios.isAxiosError(error)
    ? error.response?.status
    : undefined;

  switch (status) {
    case 400:
      return "Invalid request. Refresh and check your details.";

    case 401:
      return "Your session is unavailable. Sign in again.";

    case 403:
      return "Unable to authorize this ownership operation. Check your password and permissions.";

    case 404:
      return "This ownership transfer is no longer available.";

    case 409:
      return "The ownership state has changed. Refresh before continuing.";

    case 429:
      return "Too many requests. Please try again later.";

    default:
      return "Unable to complete the ownership operation. Refresh to check its current status before trying again.";
  }
}
