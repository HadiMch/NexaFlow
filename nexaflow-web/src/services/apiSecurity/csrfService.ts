import type { AxiosInstance } from "axios";
import {
  getSelectedAccountSession,
  captureAccountSessionRevision,
} from "./accountSessionSelection";

interface CsrfResponse {
  token: string;
}

let csrfToken: string | null = null;
let csrfRequest: Promise<string> | null = null;
let csrfGeneration = 0;
let csrfSession: string | null = null;
let csrfRevision = -1;

export function clearCsrfToken(): void {
  csrfGeneration += 1;
  csrfToken = null;
  csrfRequest = null;
  csrfSession = null;
  csrfRevision = -1;
}

export async function getCsrfToken(api: AxiosInstance): Promise<string> {
  const selectedSession = getSelectedAccountSession();

  const revision = captureAccountSessionRevision();

  if (
    csrfSession !== selectedSession ||
    csrfRevision !== revision
  ) {
    clearCsrfToken();
    csrfSession = selectedSession;
    csrfRevision = revision;
  }

  if (csrfToken !== null) {
    return csrfToken;
  }

  if (csrfRequest !== null) {
    return csrfRequest;
  }

  const generation = csrfGeneration;

  const request = api.get<CsrfResponse>("/auth/csrf").then((response) => {
    const token = response.data.token;

    if (typeof token !== "string" || token.trim().length === 0) {
      throw new Error("The server returned an invalid CSRF token.");
    }

    if (
      csrfGeneration !== generation ||
      captureAccountSessionRevision() !== revision
    ) {
      throw new Error("The authentication session changed.");
    }

    csrfToken = token;
    return token;
  });

  csrfRequest = request;

  try {
    return await request;
  } finally {
    if (csrfRequest === request) {
      csrfRequest = null;
    }
  }
}
