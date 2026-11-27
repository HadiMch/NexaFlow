import { beforeEach, describe, expect, it, vi } from "vitest";

import api from "../api";
import { passwordRecoveryService } from "../passwordRecoveryService";

vi.mock("../api", () => ({
  default: {
    post: vi.fn(),
  },
}));

describe("Password recovery request service", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("sends only the permitted recovery request fields", async () => {
    const response = {
      message: "If an eligible account exists, instructions will be sent.",
    };

    vi.mocked(api.post).mockResolvedValue({ data: response });

    const request = {
      email: "  test@example.com  ",
      userId: "unauthorized-user",
      workspaceId: "unauthorized-workspace",
    };

    await expect(
      passwordRecoveryService.requestPasswordReset(request),
    ).resolves.toEqual(response);

    expect(api.post).toHaveBeenCalledExactlyOnceWith(
      "/account/password-reset/request",
      { email: "test@example.com" },
      { signal: undefined },
    );
  });

  it("forwards the recovery request cancellation signal", async () => {
    const controller = new AbortController();

    vi.mocked(api.post).mockResolvedValue({ data: {} });

    await passwordRecoveryService.requestPasswordReset(
      { email: "test@example.com" },
      controller.signal,
    );

    expect(api.post).toHaveBeenCalledWith(
      "/account/password-reset/request",
      { email: "test@example.com" },
      { signal: controller.signal },
    );
  });

  it("does not retry a rejected recovery request", async () => {
    const error = new Error("Request rejected");

    vi.mocked(api.post).mockRejectedValue(error);

    await expect(
      passwordRecoveryService.requestPasswordReset({
        email: "test@example.com",
      }),
    ).rejects.toBe(error);

    expect(api.post).toHaveBeenCalledOnce();
  });
});
