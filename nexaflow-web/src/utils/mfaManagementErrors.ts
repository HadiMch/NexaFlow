import axios from "axios";

export function getMfaManagementError(error: unknown): string {
  if (axios.isAxiosError(error)) {
    switch (error.response?.status) {
      case 400:
        return "Unable to verify your credentials. Check your password and code.";
      case 401:
        return "Your session is no longer available. Sign in again.";
      case 404:
        return "Two-factor authentication is currently unavailable.";
      case 409:
        return "The security settings have changed. Refresh and try again.";
      case 429:
        return "Too many attempts. Please wait before trying again.";
    }
  }

  return "Unable to complete the security operation. Please try again.";
}
