import { describe, expect, it, vi } from "vitest";

import {
  captureSessionGeneration,
  invalidateSessionGeneration,
  resetSessionExpiration,
  subscribeToSessionGeneration,
} from "./sessionEvents";

describe("Authentication generation subscriptions", () => {
  it("notifies subscribers when authentication is reset", () => {
    const listener = vi.fn();
    const unsubscribe = subscribeToSessionGeneration(listener);

    try {
      const previous = captureSessionGeneration();

      resetSessionExpiration();

      expect(captureSessionGeneration()).toBe(previous + 1);
      expect(listener).toHaveBeenCalledOnce();
    } finally {
      unsubscribe();
    }
  });

  it("notifies subscribers when authentication is invalidated", () => {
    const listener = vi.fn();
    const unsubscribe = subscribeToSessionGeneration(listener);

    try {
      const previous = captureSessionGeneration();

      invalidateSessionGeneration();

      expect(captureSessionGeneration()).toBe(previous + 1);
      expect(listener).toHaveBeenCalledOnce();
    } finally {
      unsubscribe();
      resetSessionExpiration();
    }
  });

  it("does not notify removed subscribers", () => {
    const listener = vi.fn();
    const unsubscribe = subscribeToSessionGeneration(listener);

    unsubscribe();

    resetSessionExpiration();

    expect(listener).not.toHaveBeenCalled();
  });
});
