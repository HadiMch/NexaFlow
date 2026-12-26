import axios from "axios";
import { getLoginError } from "./loginErrors";

export function getMfaLoginError(error: unknown): {
  message: string;
  lockoutSeconds?: number;
} {
  if (axios.isAxiosError(error)) {
    const status = error.response?.status;
    const body = error.response?.data as
      | {
          code?: string;
          retryAfterSeconds?: number;
        }
      | undefined;

    if (status === 429) {
      const seconds = body?.retryAfterSeconds;

      return {
        message: body?.code === "account_locked"
          ? "Your account is temporarily locked after too many unsuccessful attempts. Please wait before trying again."
          : "Too many unsuccessful attempts. Please wait before trying again.",
        lockoutSeconds:
          typeof seconds === "number" &&
          Number.isFinite(seconds) &&
          seconds > 0
            ? Math.ceil(seconds)
            : 900,
      };
    }

    if (status === 401) {
      return {
        message:
          "Unable to verify the code. It may be incorrect or expired. Check your code or restart sign in.",
      };
    }

    if (status === 409) {
      return getLoginError(error);
    }
  }

  return {
    message:
      "Verification is temporarily unavailable. Please try again.",
  };
}
