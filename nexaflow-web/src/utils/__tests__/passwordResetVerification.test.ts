import { describe, expect, it } from "vitest";

import {
  parsePasswordResetVerification,
} from "../passwordResetVerification";

const requestId = "27e40bd7-36d1-48b7-9fb4-808bc85d2c01";
const token = "test-password-reset-token-0001";

describe("Password reset verification parser", () => {
  it("accepts valid fragment credentials", () => {
    expect(
      parsePasswordResetVerification(
        `#requestId=${requestId}&token=${token}`,
      ),
    ).toEqual({ requestId, token });
  });

  it("accepts reversed parameter order", () => {
    expect(
      parsePasswordResetVerification(
        `#token=${token}&requestId=${requestId}`,
      ),
    ).toEqual({ requestId, token });
  });

  it.each([
    "",
    "#",
    `?requestId=${requestId}&token=${token}`,
    `#requestId=${requestId}`,
    `#token=${token}`,
    "#requestId=invalid&token=valid",
    "#requestId=00000000-0000-0000-0000-000000000000&token=valid",
    `#requestId=${requestId}&token=`,
    `#requestId=${requestId}&token=invalid%20token`,
    `#requestId=${requestId}&token=invalid%0Atoken`,
    `#requestId=${requestId}&token=invalid%2Btoken`,
    `#requestId=${requestId}&token=${token}&token=duplicate`,
    `#requestId=${requestId}&requestId=${requestId}&token=${token}`,
    `#requestId=${requestId}&token=${token}&userId=other`,
    `#requestId=${requestId}&token=${"a".repeat(4097)}`,
    `#requestId=${requestId}&token=${"a".repeat(9000)}`,
  ])("rejects malformed or unexpected verification input", (fragment) => {
    expect(parsePasswordResetVerification(fragment)).toBeNull();
  });

  it("accepts the maximum token length", () => {
    const maximumToken = "a".repeat(4096);

    expect(
      parsePasswordResetVerification(
        `#requestId=${requestId}&token=${maximumToken}`,
      ),
    ).toEqual({
      requestId,
      token: maximumToken,
    });
  });
});
