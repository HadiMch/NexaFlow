import { beforeEach, describe, expect, it, vi } from "vitest";
import {
  browserSupportsWebAuthn,
  startAuthentication,
} from "@simplewebauthn/browser";

import api from "./api";
import { accountPasskeyService } from "./accountPasskeyService";

vi.mock("@simplewebauthn/browser", () => ({
  browserSupportsWebAuthn: vi.fn(),
  startAuthentication: vi.fn(),
  startRegistration: vi.fn(),
}));

vi.mock("./api", () => ({
  default: {
    get: vi.fn(),
    post: vi.fn(),
    put: vi.fn(),
    delete: vi.fn(),
  },
}));

describe("Passkey authentication flow", () => {
  const ceremonyId = "d7c2f35a-1f22-4f2a-a845-ef239b0a4d81";

  const publicKey = {
    challenge: "AQID",
    rpId: "localhost",
    allowCredentials: [],
    userVerification: "required",
  };

  const assertionResponse = {
    id: "credential-id",
    rawId: "AQID",
    response: {
      authenticatorData: "AQID",
      clientDataJSON: "AQID",
      signature: "AQID",
      userHandle: null,
    },
    type: "public-key",
    clientExtensionResults: {},
  };

  const authenticatedUser = {
    id: "passkey-user",
    email: "passkey@example.com",
    sessionId: "1234567890abcdef1234567890abcdef",
    workspaces: [],
  };

  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(browserSupportsWebAuthn).mockReturnValue(true);
  });

  it("completes the server challenge and browser assertion flow", async () => {
    vi.mocked(api.post)
      .mockResolvedValueOnce({
        data: { ceremonyId, publicKey },
      } as never)
      .mockResolvedValueOnce({
        data: authenticatedUser,
      } as never);

    vi.mocked(startAuthentication).mockResolvedValue(
      assertionResponse as never,
    );

    const result = await accountPasskeyService.authenticate();

    expect(api.post).toHaveBeenNthCalledWith(
      1,
      "/auth/passkeys/options",
    );

    expect(startAuthentication).toHaveBeenCalledWith({
      optionsJSON: publicKey,
    });

    expect(api.post).toHaveBeenNthCalledWith(
      2,
      "/auth/passkeys/complete",
      { ceremonyId, assertionResponse },
    );

    expect(result).toEqual(authenticatedUser);
  });

  it("does not start authentication when WebAuthn is unsupported", async () => {
    vi.mocked(browserSupportsWebAuthn).mockReturnValue(false);

    await expect(
      accountPasskeyService.authenticate(),
    ).rejects.toThrow(
      "Passkeys are not supported by this browser or device.",
    );

    expect(api.post).not.toHaveBeenCalled();
    expect(startAuthentication).not.toHaveBeenCalled();
  });

  it("handles user cancellation without submitting an assertion", async () => {
    vi.mocked(api.post).mockResolvedValueOnce({
      data: { ceremonyId, publicKey },
    } as never);

    vi.mocked(startAuthentication).mockRejectedValueOnce(
      new DOMException("User cancelled", "NotAllowedError"),
    );

    await expect(
      accountPasskeyService.authenticate(),
    ).rejects.toThrow("Passkey sign-in was cancelled.");

    expect(api.post).toHaveBeenCalledTimes(1);
  });

  it("recognizes WebAuthn cancellation without requiring a DOMException instance", async () => {
    vi.mocked(api.post).mockResolvedValueOnce({
      data: { ceremonyId, publicKey },
    } as never);

    const cancellation = Object.assign(
      new Error("The operation either timed out or was not allowed."),
      { name: "NotAllowedError" },
    );

    vi.mocked(startAuthentication).mockRejectedValueOnce(cancellation);

    await expect(
      accountPasskeyService.authenticate(),
    ).rejects.toThrow("Passkey sign-in was cancelled.");

    expect(api.post).toHaveBeenCalledTimes(1);
  });
  it("preserves server authentication errors", async () => {
    const serverError = new Error("Authentication failed");

    vi.mocked(api.post)
      .mockResolvedValueOnce({
        data: { ceremonyId, publicKey },
      } as never)
      .mockRejectedValueOnce(serverError);

    vi.mocked(startAuthentication).mockResolvedValue(
      assertionResponse as never,
    );

    await expect(
      accountPasskeyService.authenticate(),
    ).rejects.toBe(serverError);

    expect(api.post).toHaveBeenCalledTimes(2);
  });

  it("binds Remember me to ceremony creation only", async () => {
    vi.mocked(api.post)
      .mockResolvedValueOnce({
        data: { ceremonyId, publicKey },
      } as never)
      .mockResolvedValueOnce({
        data: authenticatedUser,
      } as never);

    vi.mocked(startAuthentication).mockResolvedValueOnce(
      assertionResponse as never,
    );

    const result = await accountPasskeyService.authenticate(true);

    expect(api.post).toHaveBeenNthCalledWith(
      1,
      "/auth/passkeys/options",
      { rememberMe: true },
    );

    expect(api.post).toHaveBeenNthCalledWith(
      2,
      "/auth/passkeys/complete",
      { ceremonyId, assertionResponse },
    );

    expect(result).toEqual(authenticatedUser);
  });
});