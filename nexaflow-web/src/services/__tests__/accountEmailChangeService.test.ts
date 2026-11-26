import { beforeEach, describe, expect, it, vi } from "vitest";

import api from "../api";

import { accountEmailChangeService } from "../accountEmailChangeService";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
  notifySessionExpired,
} from "../apiSecurity/sessionEvents";

vi.mock("../api", () => ({
  default: {
    post: vi.fn(),
  },
}));

vi.mock("../apiSecurity/sessionEvents", () => ({
  captureSessionGeneration: vi.fn(),
  isCurrentSessionGeneration: vi.fn(),
  notifySessionExpired: vi.fn(),
}));

const verification = {
  requestId: "27e40bd7-36d1-48b7-9fb4-808bc85d2c01",
  token: "synthetic-verification-token",
};

describe("accountEmailChangeService", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(captureSessionGeneration).mockReturnValue(10);

    vi.mocked(isCurrentSessionGeneration).mockReturnValue(true);
  });

  it("sends only the permitted request fields", async () => {
    const result = {
      message: "Verification email sent.",
      expiresAt: "2026-11-26T18:30:00Z",
    };

    vi.mocked(api.post).mockResolvedValue({ data: result });

    const request = {
      newEmail: "  new@example.com  ",
      currentPassword: "  ExactPassword!2026  ",
      userId: "unauthorized-user",
      role: "Admin",
    };

    await expect(
      accountEmailChangeService.requestEmailChange(request),
    ).resolves.toEqual(result);

    expect(api.post).toHaveBeenCalledWith(
      "/account/email-change/request",
      {
        newEmail: "new@example.com",
        currentPassword: "  ExactPassword!2026  ",
      },
      { signal: undefined },
    );

    expect(notifySessionExpired).not.toHaveBeenCalled();
  });

  it("forwards the cancellation signal", async () => {
    const controller = new AbortController();

    vi.mocked(api.post).mockResolvedValue({ data: {} });

    await accountEmailChangeService.requestEmailChange(
      {
        newEmail: "new@example.com",
        currentPassword: "SyntheticPassword",
      },
      controller.signal,
    );

    expect(api.post).toHaveBeenCalledWith(
      "/account/email-change/request",
      {
        newEmail: "new@example.com",
        currentPassword: "SyntheticPassword",
      },
      { signal: controller.signal },
    );
  });

  it("propagates request failure without ending the session", async () => {
    const error = new Error("Request rejected");

    vi.mocked(api.post).mockRejectedValue(error);

    await expect(
      accountEmailChangeService.requestEmailChange({
        newEmail: "new@example.com",
        currentPassword: "SyntheticPassword",
      }),
    ).rejects.toBe(error);

    expect(notifySessionExpired).not.toHaveBeenCalled();
    expect(api.post).toHaveBeenCalledTimes(1);
  });

  it("confirms using only the request ID and token", async () => {
    const result = {
      message: "Email address changed successfully.",
      requiresReauthentication: true,
    };

    vi.mocked(api.post).mockResolvedValue({ data: result });

    await expect(
      accountEmailChangeService.confirmEmailChange({
        ...verification,
      }),
    ).resolves.toEqual(result);

    expect(api.post).toHaveBeenCalledWith(
      "/account/email-change/confirm",
      verification,
    );

    expect(isCurrentSessionGeneration).toHaveBeenCalledWith(10);

    expect(notifySessionExpired).toHaveBeenCalledTimes(1);
  });

  it("does not invalidate a newer authentication session", async () => {
    vi.mocked(api.post).mockResolvedValue({
      data: {
        requiresReauthentication: true,
      },
    });

    vi.mocked(isCurrentSessionGeneration).mockReturnValue(false);

    await accountEmailChangeService.confirmEmailChange(verification);

    expect(notifySessionExpired).not.toHaveBeenCalled();
  });

  it("does not end the session after rejected confirmation", async () => {
    const error = new Error("Invalid verification");

    vi.mocked(api.post).mockRejectedValue(error);

    await expect(
      accountEmailChangeService.confirmEmailChange(verification),
    ).rejects.toBe(error);

    expect(notifySessionExpired).not.toHaveBeenCalled();
    expect(api.post).toHaveBeenCalledTimes(1);
  });

  it("does not invalidate the session without reauthentication instruction", async () => {
    vi.mocked(api.post).mockResolvedValue({
      data: {
        requiresReauthentication: false,
      },
    });

    await accountEmailChangeService.confirmEmailChange(verification);

    expect(notifySessionExpired).not.toHaveBeenCalled();
  });
});
