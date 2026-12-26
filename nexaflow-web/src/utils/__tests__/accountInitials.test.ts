import { describe, expect, it } from "vitest";
import { getAccountInitials } from "../accountInitials";

describe("Account initials", () => {
  it("uses first and last names", () => {
    expect(getAccountInitials("Hadi", "Mcheimech")).toBe("HM");
  });

  it("trims surrounding whitespace", () => {
    expect(getAccountInitials(" Hadi ", " Mcheimech ")).toBe("HM");
  });

  it("supports a display name", () => {
    expect(getAccountInitials(null, null, "Alex Smith")).toBe("AS");
  });

  it("supports a single name", () => {
    expect(getAccountInitials("Alex")).toBe("AL");
  });

  it("falls back to the email address", () => {
    expect(
      getAccountInitials(null, null, null, "alex@example.com"),
    ).toBe("AL");
  });

  it("supports missing account names", () => {
    expect(getAccountInitials()).toBe("?");
  });

  it("supports Unicode names", () => {
    expect(getAccountInitials("Émile", "Öztürk")).toBe("ÉÖ");
  });
});
