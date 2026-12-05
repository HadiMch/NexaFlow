import axios from "axios";

type RegistrationOperation =
  | "register"
  | "confirm"
  | "resend";

export function getAccountRegistrationError(
  error: unknown,
  operation: RegistrationOperation,
): string {
  if (axios.isAxiosError(error)) {
    switch (error.response?.status) {
      case 400:
        return operation === "confirm"
          ? "The verification link or password is invalid or expired."
          : "Check your registration details and try again.";

      case 401:
      case 403:
        return "Unable to complete the request. Please try again.";

      case 409:
        return "Unable to complete the request. Please try again.";

      case 429:
        return "Too many requests. Please wait before trying again.";

      case 503:
        return "Account registration is currently unavailable.";
    }
  }

  switch (operation) {
    case "register":
      return "Unable to submit registration. Please try again.";

    case "confirm":
      return "Unable to verify your account. Please try again.";

    case "resend":
      return "Unable to request verification instructions. Please try again.";
  }
}
