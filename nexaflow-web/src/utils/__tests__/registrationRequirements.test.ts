import { describe, expect, it } from "vitest";

import {
  isValidRegistrationRequest,
  isValidRegistrationWorkspaceName,
  isValidRegistrationDisplayName,
} from "../accountRegistrationValidation";

const validRequest = {
  email: "person@example.com",
  displayName: "Example User",
  password: "StrongPassword123!",
  confirmPassword: "StrongPassword123!",
  workspaceName: "",
};

describe("Updated registration requirements", () => {
  it.each(["", " ", "   "])(
    "accepts optional workspace name %j",
    (workspaceName) => {
      expect(
        isValidRegistrationWorkspaceName(workspaceName),
      ).toBe(true);

      expect(
        isValidRegistrationRequest({
          ...validRequest,
          workspaceName,
        }),
      ).toBe(true);
    },
  );

  it.each(["", "   ", "A".repeat(101), "Name\nInvalid"])(
    "rejects invalid display name %j",
    (displayName) => {
      expect(
        isValidRegistrationDisplayName(displayName),
      ).toBe(false);

      expect(
        isValidRegistrationRequest({
          ...validRequest,
          displayName,
        }),
      ).toBe(false);
    },
  );

  it("accepts registration without a profile photo", () => {
    expect(
      isValidRegistrationRequest({
        ...validRequest,
        profilePhoto: null,
      }),
    ).toBe(true);
  });

  it("accepts a supported optional photo", () => {
    const photo = new File(["image"], "photo.jpg", {
      type: "image/jpeg",
    });

    expect(
      isValidRegistrationRequest({
        ...validRequest,
        profilePhoto: photo,
      }),
    ).toBe(true);
  });

  it("rejects an unsupported optional photo", () => {
    const photo = new File(["invalid"], "photo.svg", {
      type: "image/svg+xml",
    });

    expect(
      isValidRegistrationRequest({
        ...validRequest,
        profilePhoto: photo,
      }),
    ).toBe(false);
  });
});
