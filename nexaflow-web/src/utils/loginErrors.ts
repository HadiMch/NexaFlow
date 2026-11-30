interface LoginErrorResult {
  message: string;
  lockoutSeconds?: number;
}

export function getLoginError(error: unknown): LoginErrorResult {
  const response =
    typeof error === "object" &&
    error !== null &&
    "response" in error
      ? (error as {
          response?: {
            status?: number;
            data?: {
              retryAfterSeconds?: number;
              code?: string;
            };
            headers?: Record<string, unknown>;
          };
        }).response
      : undefined;

  if (response?.status === 429) {
    const bodySeconds = response.data?.retryAfterSeconds;
    const headerSeconds = Number(response.headers?.["retry-after"]);

    return {
      message:
        "Too many unsuccessful sign-in attempts. Please wait before trying again.",
      lockoutSeconds:
        typeof bodySeconds === "number"
          ? bodySeconds
          : headerSeconds,
    };
  }

  if (
    response?.status === 409 &&
    response.data?.code === "session_capacity_reached"
  ) {
    return {
      message:
        "The browser session limit has been reached. Sign out of an existing session before continuing.",
    };
  }

  if (response?.status === 401) {
    return { message: "Invalid email or password." };
  }

  return {
    message:
      "Authentication is temporarily unavailable. Please try again.",
  };
}
