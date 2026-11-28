import { describe, expect, it } from "vitest";

import {
  describeSessionDevice,
  formatSessionDate,
} from "../sessionDevice";

describe("describeSessionDevice", () => {
  it.each([
    ["Windows Chrome/120 Edg/120", "Microsoft Edge", "Windows", false],
    ["Windows Chrome/120", "Chrome", "Windows", false],
    ["Android Chrome/120 Mobile", "Chrome", "Android", true],
    ["iPhone Safari/605", "Safari", "iOS", true],
    ["Macintosh Safari/605", "Safari", "macOS", false],
    ["Linux Firefox/120", "Firefox", "Linux", false],
    ["Windows Chrome/120 OPR/105", "Opera", "Windows", false],
    ["iPhone CriOS/120 Safari/605", "Chrome", "iOS", true],
    ["iPhone FxiOS/120 Safari/605", "Firefox", "iOS", true],
    ["Android Chrome/120 EdgA/120", "Microsoft Edge", "Android", true],
  ])(
    "recognizes %s",
    (agent, browser, platform, mobile) => {
      expect(describeSessionDevice(agent)).toEqual({
        browser,
        platform,
        mobile,
      });
    },
  );

  it("handles missing device information", () => {
    expect(describeSessionDevice(null)).toEqual({
      browser: "Unknown browser",
      platform: "Unknown platform",
      mobile: false,
    });
  });

  it("handles unrecognized device information", () => {
    expect(describeSessionDevice("Unknown")).toEqual({
      browser: "Unknown browser",
      platform: "Unknown platform",
      mobile: false,
    });
  });
});

describe("formatSessionDate", () => {
  it("handles invalid dates", () => {
    expect(formatSessionDate("invalid")).toBe("Unavailable");
  });

  it("formats valid dates", () => {
    expect(formatSessionDate("2026-11-28T12:00:00Z"))
      .not.toBe("Unavailable");
  });
});
