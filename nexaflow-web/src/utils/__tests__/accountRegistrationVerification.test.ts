import { describe, expect, it } from "vitest";

import {
  decodeRegistrationToken,
  parseRegistrationVerification,
} from "../accountRegistrationVerification";

const requestId = "12345678-1234-1234-1234-123456789abc";

function encode(value: string): string {
  return btoa(value)
    .replace(/\+/g, "-")
    .replace(/\//g, "_")
    .replace(/=+$/, "");
}

const token = encode(String.fromCharCode(...Array(32).fill(255)));
const encodedToken = encode(token);

const fragment =
  `#requestId=${requestId}&token=${encodedToken}`;

describe("registration token decoding", () => {
  it("decodes the backend-compatible token", () => {
    expect(token).toHaveLength(43);
    expect(encodedToken).toHaveLength(58);
    expect(decodeRegistrationToken(encodedToken)).toBe(token);
  });

  it("accepts canonical tokens containing URL-safe characters", () => {
    const raw = encode(String.fromCharCode(...Array(32).fill(251)));

    expect(decodeRegistrationToken(encode(raw))).toBe(raw);
  });

  it.each([
    "",
    "invalid",
    token,
    `${encodedToken}=`,
    encode(encodedToken),
    encode("a".repeat(42)),
    encode("a".repeat(44)),
    encode("a".repeat(43)),
    encode("\u0000".repeat(43)),
    encode(String.fromCharCode(...Array(43).fill(255))),
    "a".repeat(4096),
    `${encodedToken.slice(0, -1)}!`,
  ])("rejects malformed or incorrectly encoded tokens", (value) => {
    expect(decodeRegistrationToken(value)).toBeNull();
  });

  it("rejects noncanonical outer encoding", () => {
    const modified = `${encodedToken.slice(0, -1)}B`;

    expect(decodeRegistrationToken(modified)).toBeNull();
  });
});

describe("registration verification parsing", () => {
  it("returns decoded verification credentials", () => {
    expect(parseRegistrationVerification(fragment)).toEqual({
      requestId,
      token,
    });
  });

  it("accepts reversed parameter ordering", () => {
    expect(parseRegistrationVerification(
      `#token=${encodedToken}&requestId=${requestId}`,
    )).toEqual({ requestId, token });
  });

  it("accepts uppercase GUIDs", () => {
    expect(parseRegistrationVerification(
      `#requestId=${requestId.toUpperCase()}&token=${encodedToken}`,
    )).not.toBeNull();
  });

  it.each([
    "",
    "#",
    fragment.slice(1),
    `?requestId=${requestId}&token=${encodedToken}`,
    `#requestId=${requestId}`,
    `#token=${encodedToken}`,
    `#requestId=invalid&token=${encodedToken}`,
    `#requestId=00000000-0000-0000-0000-000000000000&token=${encodedToken}`,
    `#requestId=${requestId}&token=`,
    `#requestId=${requestId}&token=a+b`,
    `#requestId=${requestId}&token=a%00b`,
    `#requestId=${requestId}&token=a%0Ab`,
    `#requestId=${requestId}&token=a/b`,
    `#requestId=${requestId}&token=a=b`,
    `${fragment}&token=${encodedToken}`,
    `${fragment}&requestId=${requestId}`,
    `${fragment}&unexpected=value`,
    `#requestId=${requestId}&token=${"a".repeat(8192)}`,
  ])("rejects invalid verification fragments", (value) => {
    expect(parseRegistrationVerification(value)).toBeNull();
  });
});
