import { describe, expect, it } from "vitest";

import {
  parseEmailChangeVerification,
} from "../emailChangeVerification";

const REQUEST_ID = "27e40bd7-36d1-48b7-9fb4-808bc85d2c01";
const TOKEN = "test-email-change-token-0001";

const VALID_FRAGMENT =
  `#requestId=${REQUEST_ID}&token=${TOKEN}`;

describe("parseEmailChangeVerification", () => {
  it("extracts a valid verification fragment", () => {
    expect(
      parseEmailChangeVerification(VALID_FRAGMENT),
    ).toEqual({
      requestId: REQUEST_ID,
      token: TOKEN,
    });
  });

  it("accepts either parameter order", () => {
    expect(
      parseEmailChangeVerification(
        `#token=${TOKEN}&requestId=${REQUEST_ID}`,
      ),
    ).toEqual({
      requestId: REQUEST_ID,
      token: TOKEN,
    });
  });

  it.each([
    "",
    "#",
    `?requestId=${REQUEST_ID}&token=${TOKEN}`,
    `#requestId=${REQUEST_ID}`,
    `#token=${TOKEN}`,
    `#requestId=invalid&token=${TOKEN}`,
    `#requestId=00000000-0000-0000-0000-000000000000&token=${TOKEN}`,
    `#requestId=${REQUEST_ID}&token=`,
    `#requestId=${REQUEST_ID}&token=invalid%20token`,
    `#requestId=${REQUEST_ID}&token=invalid%0Atoken`,
    `#requestId=${REQUEST_ID}&token=invalid+token`,
    `#requestId=${REQUEST_ID}&token=invalid%3Cscript%3E`,
    `#requestId=${REQUEST_ID}&token=${"a".repeat(4097)}`,
    `${VALID_FRAGMENT}&token=duplicate`,
    `${VALID_FRAGMENT}&requestId=${REQUEST_ID}`,
    `#${"a".repeat(8193)}`,
  ])("rejects malformed verification fragments", (fragment) => {
    expect(
      parseEmailChangeVerification(fragment),
    ).toBeNull();
  });

  it("does not return additional untrusted parameters", () => {
    expect(
      parseEmailChangeVerification(
        `${VALID_FRAGMENT}&userId=another-user&role=Admin`,
      ),
    ).toEqual({
      requestId: REQUEST_ID,
      token: TOKEN,
    });
  });

  it("preserves the encoded verification token exactly", () => {
    const token = "test-email-change-token-0001";

    expect(
      parseEmailChangeVerification(
        `#requestId=${REQUEST_ID}&token=${token}`,
      )?.token,
    ).toBe(token);
  });
});
