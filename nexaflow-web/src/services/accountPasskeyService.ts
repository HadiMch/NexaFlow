import {
  browserSupportsWebAuthn,
  startAuthentication,
  startRegistration,
} from "@simplewebauthn/browser";

import api from "./api";
import type { AuthenticatedUser } from "./authService";

type RegistrationOptions =
  Parameters<typeof startRegistration>[0]["optionsJSON"];

type AuthenticationOptions =
  Parameters<typeof startAuthentication>[0]["optionsJSON"];

export interface PasskeySummary {
  id: string;
  name: string;
  createdAt: string;
  lastUsedAt: string | null;
}

interface CeremonyOptions<T> {
  ceremonyId: string;
  publicKey: T;
}

export interface PasskeyEnrollmentResult {
  id: string;
  name: string;
  createdAt: string;
}

export type PasskeyAuthenticationResult = AuthenticatedUser;
export interface PasskeyDeactivationProof {
  ceremonyId: string;
  assertionResponse: Awaited<ReturnType<typeof startAuthentication>>;
}

function isWebAuthnCancellationError(error: unknown): boolean {
  if (typeof error !== "object" || error === null) {
    return false;
  }

  const name = (error as { name?: unknown }).name;

  return name === "NotAllowedError" || name === "AbortError";
}
function requireBrowserSupport(): void {
  if (!browserSupportsWebAuthn()) {
    throw new Error(
      "Passkeys are not supported by this browser or device.",
    );
  }
}

export const accountPasskeyService = {
  isSupported(): boolean {
    return browserSupportsWebAuthn();
  },

  async list(): Promise<PasskeySummary[]> {
    const response = await api.get<PasskeySummary[]>("/account/passkeys");
    return response.data;
  },

  async enroll(name: string): Promise<PasskeyEnrollmentResult> {
    requireBrowserSupport();

    const normalizedName = name.trim();

    if (!normalizedName || normalizedName.length > 100) {
      throw new Error("Enter a passkey name between 1 and 100 characters.");
    }

    const options = await api.post<CeremonyOptions<RegistrationOptions>>(
      "/account/passkeys/enrollment/options",
    );

    const attestationResponse = await startRegistration({
      optionsJSON: options.data.publicKey,
    });

    const completed =
      await api.post<PasskeyEnrollmentResult>(
        "/account/passkeys/enrollment/complete",
        {
          ceremonyId: options.data.ceremonyId,
          name: normalizedName,
          attestationResponse,
        },
      );

    return completed.data;
  },

  async authenticate(rememberMe = false): Promise<PasskeyAuthenticationResult> {
    requireBrowserSupport();

    try {
      const options = rememberMe
        ? await api.post<CeremonyOptions<AuthenticationOptions>>(
            "/auth/passkeys/options",
            { rememberMe: true },
          )
        : await api.post<CeremonyOptions<AuthenticationOptions>>(
            "/auth/passkeys/options",
          );

      const assertionResponse = await startAuthentication({
        optionsJSON: options.data.publicKey,
      });

      const completed = await api.post<PasskeyAuthenticationResult>(
        "/auth/passkeys/complete",
        {
          ceremonyId: options.data.ceremonyId,
          assertionResponse,
        },
      );

      return completed.data;
    } catch (error) {
      if (isWebAuthnCancellationError(error)) {
        throw new Error("Passkey sign-in was cancelled.", { cause: error });
      }

      throw error;
    }
  },

  async authenticateForDeactivation(): Promise<PasskeyDeactivationProof> {
    requireBrowserSupport();

    try {
      const options = await api.post<CeremonyOptions<AuthenticationOptions>>(
        "/account/deactivation/passkey/options",
      );

      const assertionResponse = await startAuthentication({
        optionsJSON: options.data.publicKey,
      });

      return {
        ceremonyId: options.data.ceremonyId,
        assertionResponse,
      };
    } catch (error) {
      if (isWebAuthnCancellationError(error)) {
        throw new Error("Passkey verification was cancelled.", {
          cause: error,
        });
      }

      throw error;
    }
  },
  async rename(passkeyId: string, name: string): Promise<void> {
    const normalizedName = name.trim();

    if (
      !passkeyId ||
      !normalizedName ||
      normalizedName.length > 100
    ) {
      throw new Error("Enter a passkey name between 1 and 100 characters.");
    }

    await api.put(`/account/passkeys/${passkeyId}`, {
      name: normalizedName,
    });
  },
  async revoke(passkeyId: string): Promise<void> {
    await api.delete(`/account/passkeys/${passkeyId}`);
  },
};
