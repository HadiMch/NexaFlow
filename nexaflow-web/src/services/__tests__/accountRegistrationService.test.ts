import { beforeEach, describe, expect, it, vi } from "vitest";

import api from "../api";
import { accountRegistrationService } from "../accountRegistrationService";

vi.mock("../api", () => ({
  default: {
    post: vi.fn(),
  },
}));

const post = vi.mocked(api.post);

describe("accountRegistrationService", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("submits only the expected registration fields", async () => {
    const data = { message: "Verification requested." };
    post.mockResolvedValue({ data });

    const signal = new AbortController().signal;

    const result = await accountRegistrationService.register({
      email: " person@example.com ",
      displayName: " Example User ",
      password: " StrongPassword123! ",
      confirmPassword: " StrongPassword123! ",
      workspaceName: " My Workspace ",
    }, signal);

    expect(post).toHaveBeenCalledExactlyOnceWith(
      "/auth/register",
      {
        email: "person@example.com",
        displayName: "Example User",
        password: " StrongPassword123! ",
        confirmPassword: " StrongPassword123! ",
        workspaceName: "My Workspace",
      },
      { signal },
    );

    expect(result).toEqual(data);
  });

  it("submits verification credentials without alteration", async () => {
    const data = {
      message: "Account verified successfully.",
      requiresSignIn: true,
    };

    post.mockResolvedValue({ data });

    const signal = new AbortController().signal;

    const request = {
      requestId: "12345678-1234-1234-1234-123456789abc",
      token: "verification-token",
      password: " StrongPassword123! ",
    };

    const result = await accountRegistrationService.confirm(
      request,
      signal,
    );

    expect(post).toHaveBeenCalledExactlyOnceWith(
      "/auth/register/confirm",
      request,
      { signal },
    );

    expect(result).toEqual(data);
  });

  it("submits only the trimmed email when resending", async () => {
    const data = { message: "Verification requested." };
    post.mockResolvedValue({ data });

    const signal = new AbortController().signal;

    const result = await accountRegistrationService.resend({
      email: " person@example.com ",
    }, signal);

    expect(post).toHaveBeenCalledExactlyOnceWith(
      "/auth/register/resend",
      { email: "person@example.com" },
      { signal },
    );

    expect(result).toEqual(data);
  });

  it("propagates registration failures", async () => {
    const error = new Error("Registration unavailable");
    post.mockRejectedValue(error);

    await expect(accountRegistrationService.register({
      email: "person@example.com",
      password: "StrongPassword123!",
      confirmPassword: "StrongPassword123!",
      workspaceName: "My Workspace",
    })).rejects.toBe(error);
  });

  it("propagates confirmation failures", async () => {
    const error = new Error("Invalid verification");
    post.mockRejectedValue(error);

    await expect(accountRegistrationService.confirm({
      requestId: "12345678-1234-1234-1234-123456789abc",
      token: "verification-token",
      password: "StrongPassword123!",
    })).rejects.toBe(error);
  });

  it("propagates resend failures", async () => {
    const error = new Error("Request unavailable");
    post.mockRejectedValue(error);

    await expect(accountRegistrationService.resend({
      email: "person@example.com",
    })).rejects.toBe(error);
  });
});
