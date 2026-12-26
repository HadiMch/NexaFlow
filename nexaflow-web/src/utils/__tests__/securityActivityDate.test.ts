import { describe, expect, it } from "vitest";

import {
  localCalendarDate,
  securityActivityDateRange,
  shiftCalendarDate,
} from "../securityActivityDate";

describe("Security activity calendar dates", () => {
  it("formats local calendar dates", () => {
    expect(localCalendarDate(new Date(2026, 11, 17, 23, 59)))
      .toBe("2026-12-17");
  });

  it("handles month boundaries", () => {
    expect(shiftCalendarDate("2026-12-01", -1))
      .toBe("2026-11-30");
  });

  it("handles year boundaries", () => {
    expect(shiftCalendarDate("2026-12-31", 1))
      .toBe("2027-01-01");
  });

  it("handles leap years", () => {
    expect(shiftCalendarDate("2028-02-28", 1))
      .toBe("2028-02-29");
  });

  it("rejects invalid calendar dates", () => {
    expect(() => securityActivityDateRange("2026-02-30"))
      .toThrow();
  });

  it("rejects malformed dates", () => {
    expect(() => securityActivityDateRange("invalid"))
      .toThrow();
  });

  it.each(["2026-03-08", "2026-11-01", "2026-12-17"])(
    "uses consecutive local midnights for %s",
    (date) => {
      const range = securityActivityDateRange(date);
      const start = new Date(range.fromUtc);
      const end = new Date(range.toUtc);

      expect(localCalendarDate(start)).toBe(date);
      expect(start.getHours()).toBe(0);
      expect(end.getHours()).toBe(0);
      expect(localCalendarDate(end))
        .toBe(shiftCalendarDate(date, 1));
      expect(end.getTime()).toBeGreaterThan(start.getTime());
    },
  );
});
