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

describe("confirmation success callback", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(captureSessionGeneration).mockReturnValue(10);
    vi.mocked(isCurrentSessionGeneration).mockReturnValue(true);

    vi.mocked(api.post).mockResolvedValue({
      data: {
        requiresReauthentication: true,
      },
    });
  });

  it("runs confirmation callback before ending the session", async () => {
    const operations: string[] = [];

    vi.mocked(notifySessionExpired).mockImplementation(() => {
      operations.push("session-ended");
    });

    await accountEmailChangeService.confirmEmailChange(
      verification,
      () => operations.push("confirmed"),
    );

    expect(operations).toEqual([
      "confirmed",
      "session-ended",
    ]);
  });

  it("does not invoke callbacks for obsolete sessions", async () => {
    vi.mocked(isCurrentSessionGeneration).mockReturnValue(false);

    const callback = vi.fn();

    await accountEmailChangeService.confirmEmailChange(
      verification,
      callback,
    );

    expect(callback).not.toHaveBeenCalled();
    expect(notifySessionExpired).not.toHaveBeenCalled();
  });

  it("does not invoke callbacks after rejected confirmation", async () => {
    vi.mocked(api.post).mockRejectedValue(
      new Error("Rejected"),
    );

    const callback = vi.fn();

    await expect(
      accountEmailChangeService.confirmEmailChange(
        verification,
        callback,
      ),
    ).rejects.toThrow("Rejected");

    expect(callback).not.toHaveBeenCalled();
    expect(notifySessionExpired).not.toHaveBeenCalled();
  });
});

describe("confirmation callback failure protection", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(captureSessionGeneration).mockReturnValue(10);
    vi.mocked(isCurrentSessionGeneration).mockReturnValue(true);

    vi.mocked(api.post).mockResolvedValue({
      data: {
        requiresReauthentication: true,
      },
    });
  });

  it("invalidates the session even when the callback throws", async () => {
    await expect(
      accountEmailChangeService.confirmEmailChange(
        verification,
        () => {
          throw new Error("Callback failure");
        },
      ),
    ).rejects.toThrow("Callback failure");

    expect(notifySessionExpired).toHaveBeenCalledTimes(1);
  });

  it("does not invalidate a newer session created during the callback", async () => {
    await accountEmailChangeService.confirmEmailChange(
      verification,
      () => {
        vi.mocked(
          isCurrentSessionGeneration,
        ).mockReturnValue(false);
      },
    );

    expect(notifySessionExpired).not.toHaveBeenCalled();
  });
});
