import { describe, expect, it } from "vitest";
import { getAccountNameError } from "../accountNameValidation";

describe("Account name validation", () => {
  it("accepts ordinary names", () => {
    expect(getAccountNameError("Test User", "Name")).toBe("");
  });

  it("accepts international names", () => {
    expect(getAccountNameError("محمد", "Name")).toBe("");
  });

  it("accepts surrounding whitespace", () => {
    expect(getAccountNameError("  Test  ", "Name")).toBe("");
  });

  it("rejects empty required names", () => {
    expect(getAccountNameError("", "First name"))
      .toBe("First name is required.");
  });

  it("rejects whitespace-only names", () => {
    expect(getAccountNameError("   ", "Last name"))
      .toBe("Last name is required.");
  });

  it("allows optional empty names", () => {
    expect(getAccountNameError("", "Name", false)).toBe("");
  });

  it("accepts the maximum supported length", () => {
    expect(getAccountNameError("a".repeat(100), "Name")).toBe("");
  });

  it("rejects excessive length", () => {
    expect(getAccountNameError("a".repeat(101), "Name"))
      .toContain("100 characters");
  });

  it("rejects embedded control characters", () => {
    expect(getAccountNameError("Test\u0000User", "Name"))
      .toContain("unsupported characters");
  });
});
