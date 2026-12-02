import { describe, expect, it } from "vitest";

import { getOwnershipTransferError } from "../workspaceOwnershipTransferErrors";

describe("ownership transfer error messages", () => {
  it.each([
    [400, "Invalid request"],
    [401, "session is unavailable"],
    [403, "Unable to authorize"],
    [404, "no longer available"],
    [409, "ownership state has changed"],
    [429, "Too many requests"],
    [500, "Unable to complete"],
  ])("maps HTTP %s safely", (status, expected) => {
    const error = {
      isAxiosError: true,
      response: {
        status,
        data: { message: "private server details" },
      },
      config: {
        data: '{"password":"private-password"}',
      },
    };

    const message = getOwnershipTransferError(error);

    expect(message).toContain(expected);
    expect(message).not.toContain("private-password");
    expect(message).not.toContain("private server details");
  });

  it("does not expose unexpected error contents", () => {
    const message = getOwnershipTransferError(
      new Error("private internal information"),
    );

    expect(message).not.toContain("private internal information");
    expect(message).toContain("Unable to complete");
  });
});
