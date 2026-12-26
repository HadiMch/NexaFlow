import { describe, expect, it } from "vitest";

import {
  isValidRegistrationEmail,
  isValidRegistrationPassword,
  isValidRegistrationWorkspaceName,
  isValidRegistrationRequest,
} from "../accountRegistrationValidation";

describe("registration email validation", () => {
  it.each([
    "person@example.com",
    " person@example.com ",
    "person+test@example.com",
  ])("accepts %s", (email) => {
    expect(isValidRegistrationEmail(email)).toBe(true);
  });

  it.each([
    "",
    " ",
    "invalid",
    "@example.com",
    "person@",
    "person@@example.com",
    "person name@example.com",
    "person\u0000@example.com",
    `${"a".repeat(250)}@example.com`,
  ])("rejects invalid email", (email) => {
    expect(isValidRegistrationEmail(email)).toBe(false);
  });
});

describe("registration password validation", () => {
  it.each([
    "abcd".repeat(4),
    "abcd".repeat(32),
    "abcd".repeat(3) + "ef",
    "Strong passphrase 123!",
  ])("accepts valid password", (password) => {
    expect(isValidRegistrationPassword(password)).toBe(true);
  });

  it.each([
    "",
    "a".repeat(14),
    "abc".repeat(5),
    " ".repeat(14),
    "abcd".repeat(3) + "e",
    "abcd".repeat(32) + "e",
    "ValidPassword123\n",
    "ValidPassword123\u0000",
  ])("rejects invalid password", (password) => {
    expect(isValidRegistrationPassword(password)).toBe(false);
  });
});

describe("registration workspace validation", () => {
  it.each([
    "",
    " ",
    "My Workspace",
    " My Workspace ",
    "a".repeat(120),
  ])("accepts valid or omitted workspace name", (name) => {
    expect(isValidRegistrationWorkspaceName(name)).toBe(true);
  });

  it.each([
    "a".repeat(121),
    "Workspace\nName",
    "Workspace\u0000",
  ])("rejects invalid workspace name", (name) => {
    expect(isValidRegistrationWorkspaceName(name)).toBe(false);
  });
});

describe("registration request validation", () => {
  const validRequest = {
    displayName: "Example User",
    email: "person@example.com",
    password: "StrongPassword123!",
    confirmPassword: "StrongPassword123!",
    workspaceName: "My Workspace",
  };

  it("accepts valid registration details", () => {
    expect(isValidRegistrationRequest(validRequest)).toBe(true);
  });

  it("rejects mismatched passwords", () => {
    expect(isValidRegistrationRequest({
      ...validRequest,
      confirmPassword: "DifferentPassword123!",
    })).toBe(false);
  });

  it("rejects invalid email", () => {
    expect(isValidRegistrationRequest({
      ...validRequest,
      email: "invalid",
    })).toBe(false);
  });

  it("rejects invalid password", () => {
    expect(isValidRegistrationRequest({
      ...validRequest,
      password: "short",
      confirmPassword: "short",
    })).toBe(false);
  });

  it("rejects invalid workspace name", () => {
    expect(isValidRegistrationRequest({
      ...validRequest,
      workspaceName: "A".repeat(121),
    })).toBe(false);
  });
});
