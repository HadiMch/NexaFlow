import { describe, expect, it, vi, beforeEach } from "vitest";
import api from "./api";
import { accountPasskeyService } from "./accountPasskeyService";

vi.mock("./api", () => ({
  default: {
    get: vi.fn(),
    post: vi.fn(),
    put: vi.fn(),
    delete: vi.fn(),
  },
}));

describe("accountPasskeyService.rename", () => {
  beforeEach(() => vi.clearAllMocks());

  it("sends the normalized name to the owned passkey endpoint", async () => {
    vi.mocked(api.put).mockResolvedValue({ status: 204 } as never);

    await accountPasskeyService.rename(
      "passkey-id",
      "  My personal laptop  ",
    );

    expect(api.put).toHaveBeenCalledWith(
      "/account/passkeys/passkey-id",
      { name: "My personal laptop" },
    );
  });

  it("rejects empty names without making an API request", async () => {
    await expect(
      accountPasskeyService.rename("passkey-id", "   "),
    ).rejects.toThrow();

    expect(api.put).not.toHaveBeenCalled();
  });

  it("rejects names longer than 100 characters", async () => {
    await expect(
      accountPasskeyService.rename("passkey-id", "a".repeat(101)),
    ).rejects.toThrow();

    expect(api.put).not.toHaveBeenCalled();
  });
});
