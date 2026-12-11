import { beforeEach, describe, expect, it, vi } from "vitest";

import api from "../api";
import { notifySessionExpired } from "../apiSecurity/sessionEvents";
import { accountDeactivationService } from "../accountDeactivationService";

vi.mock("../api", () => ({
  default: {
    post: vi.fn(),
  },
}));

vi.mock("../apiSecurity/sessionEvents", () => ({
  notifySessionExpired: vi.fn(),
}));

describe("accountDeactivationService", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("sends the deactivation request and invalidates the current session", async () => {
    vi.mocked(api.post).mockResolvedValue({
      data: undefined,
    } as never);

    const request = {
      password: "ValidPassword123!",
      code: "123456",
      useRecoveryCode: false,
      confirmDeactivation: true as const,
    };

    await accountDeactivationService.deactivate(request);

    expect(api.post).toHaveBeenCalledWith(
      "/account/deactivation",
      request,
    );

    expect(notifySessionExpired).toHaveBeenCalledOnce();
  });

  it("does not invalidate the session when the server rejects deactivation", async () => {
    vi.mocked(api.post).mockRejectedValue(
      new Error("Request rejected"),
    );

    await expect(
      accountDeactivationService.deactivate({
        password: "ValidPassword123!",
        useRecoveryCode: false,
        confirmDeactivation: true,
      }),
    ).rejects.toThrow("Request rejected");

    expect(notifySessionExpired).not.toHaveBeenCalled();
  });

  it("sends passkey verification credentials when supplied", async () => {
    vi.mocked(api.post).mockResolvedValue({
      data: undefined,
    } as never);

    const request = {
      password: "ValidPassword123!",
      useRecoveryCode: false,
      passkeyCeremonyId: "ceremony-1",
      passkeyAssertion: {
        id: "credential-1",
      } as never,
      confirmDeactivation: true as const,
    };

    await accountDeactivationService.deactivate(request);

    expect(api.post).toHaveBeenCalledWith(
      "/account/deactivation",
      request,
    );

    expect(notifySessionExpired).toHaveBeenCalledOnce();
  });
});
