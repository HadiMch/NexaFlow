import { describe, expect, it } from "vitest";

import {
  getProfileInitials,
  validateProfilePhoto,
  MAX_PROFILE_PHOTO_BYTES,
} from "../accountProfilePhoto";

describe("Profile photo validation", () => {
  it.each(["image/jpeg", "image/png", "image/webp"])(
    "accepts %s",
    (type) => {
      const file = new File(["image"], "photo", { type });

      expect(validateProfilePhoto(file)).toBeNull();
    },
  );

  it.each([
    "image/svg+xml",
    "image/gif",
    "application/pdf",
    "text/html",
    "",
  ])("rejects unsupported type %s", (type) => {
    const file = new File(["invalid"], "photo", { type });

    expect(validateProfilePhoto(file)).not.toBeNull();
  });

  it("rejects empty images", () => {
    const file = new File([], "empty.png", {
      type: "image/png",
    });

    expect(validateProfilePhoto(file)).not.toBeNull();
  });

  it("accepts the exact maximum file size", () => {
    const file = new File(
      [new Uint8Array(MAX_PROFILE_PHOTO_BYTES)],
      "photo.png",
      { type: "image/png" },
    );

    expect(validateProfilePhoto(file)).toBeNull();
  });

  it("rejects files exceeding the maximum size", () => {
    const file = new File(
      [new Uint8Array(MAX_PROFILE_PHOTO_BYTES + 1)],
      "photo.png",
      { type: "image/png" },
    );

    expect(validateProfilePhoto(file)).not.toBeNull();
  });
});

describe("Profile initials", () => {
  it("prioritizes the display name", () => {
    expect(
      getProfileInitials("Hadi Mcheimech", "Other", "Name"),
    ).toBe("HM");
  });

  it("falls back to first and last names", () => {
    expect(getProfileInitials(null, "Test", "User")).toBe("TU");
  });

  it("falls back to the email", () => {
    expect(
      getProfileInitials(null, null, null, "account@example.com"),
    ).toBe("A");
  });

  it("handles missing profile information", () => {
    expect(getProfileInitials()).toBe("U");
  });

  it("handles surrounding whitespace", () => {
    expect(getProfileInitials("  Test   User  ")).toBe("TU");
  });
});
