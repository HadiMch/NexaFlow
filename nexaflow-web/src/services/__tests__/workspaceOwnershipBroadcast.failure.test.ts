import { afterEach, describe, expect, it, vi } from "vitest";

import {
  broadcastOwnershipChange,
  subscribeToOwnershipChanges,
} from "../workspaceOwnershipBroadcast";

describe("ownership broadcast transport failures", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("works safely without BroadcastChannel support", () => {
    vi.stubGlobal("BroadcastChannel", undefined);

    const unsubscribe = subscribeToOwnershipChanges(vi.fn());

    try {
      expect(() => broadcastOwnershipChange()).not.toThrow();
    } finally {
      unsubscribe();
    }
  });

  it("handles channel initialization failures", () => {
    vi.stubGlobal("BroadcastChannel", class {
      constructor() {
        throw new Error("Broadcast unavailable");
      }
    });

    const unsubscribe = subscribeToOwnershipChanges(vi.fn());

    try {
      expect(() => broadcastOwnershipChange()).not.toThrow();
    } finally {
      unsubscribe();
    }
  });
});
