import { beforeEach, describe, expect, it, vi } from "vitest";
import api from "../api";
import { externalAuthenticationService } from "../externalAuthenticationService";

vi.mock("../api", () => ({
  default: {
    get: vi.fn(),
    post: vi.fn(),
    delete: vi.fn(),
  },
}));

const launchUrl =
  "/api/auth/external/google/link/launch/0123456789abcdef0123456789abcdef";

describe("externalAuthenticationService", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("requests provider availability", async () => {
    vi.mocked(api.get).mockResolvedValue({
      data: { google: true, microsoft: false },
    });

    await expect(
      externalAuthenticationService.getProviders(),
    ).resolves.toEqual({
      google: true,
      microsoft: false,
    });
  });

  it("rejects malformed provider availability", async () => {
    vi.mocked(api.get).mockResolvedValue({
      data: { google: "enabled", microsoft: false },
    });

    await expect(
      externalAuthenticationService.getProviders(),
    ).rejects.toThrow(
      "Invalid external authentication configuration.",
    );
  });

  it("rejects incomplete provider availability", async () => {
    vi.mocked(api.get).mockResolvedValue({
      data: { google: true },
    });

    await expect(
      externalAuthenticationService.getProviders(),
    ).rejects.toThrow(
      "Invalid external authentication configuration.",
    );
  });

  it("lists connected external accounts", async () => {
    vi.mocked(api.get).mockResolvedValue({
      data: [
        { provider: "Google", displayName: "Google Account" },
      ],
    });

    await expect(
      externalAuthenticationService.listLinkedAccounts(),
    ).resolves.toEqual([
      { provider: "google", displayName: "Google Account" },
    ]);
  });

  it("rejects malformed linked account responses", async () => {
    vi.mocked(api.get).mockResolvedValue({
      data: [{ provider: "unknown", displayName: "Account" }],
    });

    await expect(
      externalAuthenticationService.listLinkedAccounts(),
    ).rejects.toThrow(
      "Invalid linked external authentication response.",
    );
  });

  it("starts secure Google account linking", async () => {
    vi.mocked(api.post).mockResolvedValue({
      data: { launchUrl },
    });

    await expect(
      externalAuthenticationService.startLink(
        "google",
        "/account",
      ),
    ).resolves.toBe(launchUrl);

    expect(api.post).toHaveBeenCalledWith(
      "/auth/external/google/link?returnPath=%2Faccount",
    );
  });

  it("rejects unsafe linking return paths", async () => {
    await expect(
      externalAuthenticationService.startLink(
        "google",
        "//attacker.example",
      ),
    ).rejects.toThrow("Invalid authentication return path.");

    expect(api.post).not.toHaveBeenCalled();
  });

  it("rejects an unexpected launch URL", async () => {
    vi.mocked(api.post).mockResolvedValue({
      data: {
        launchUrl: "https://attacker.example/launch",
      },
    });

    await expect(
      externalAuthenticationService.startLink(
        "google",
        "/account",
      ),
    ).rejects.toThrow(
      "Invalid external authentication launch URL.",
    );
  });

  it("disconnects a linked provider through the API", async () => {
    vi.mocked(api.delete).mockResolvedValue({
      data: undefined,
    });

    await externalAuthenticationService.unlink("google");

    expect(api.delete).toHaveBeenCalledWith(
      "/auth/external/google/link",
    );
  });
});
