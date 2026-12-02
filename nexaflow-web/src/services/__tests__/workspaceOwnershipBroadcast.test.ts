import { afterEach, describe, expect, it, vi } from "vitest";

import {
  broadcastOwnershipChange,
  subscribeToOwnershipChanges,
} from "../workspaceOwnershipBroadcast";

class FakeBroadcastChannel {
  static instances: FakeBroadcastChannel[] = [];

  onmessage: ((event: MessageEvent<unknown>) => void) | null = null;

  postMessage = vi.fn();
  close = vi.fn();

  readonly name: string;

  constructor(name: string) {
    this.name = name;
    FakeBroadcastChannel.instances.push(this);
  }

  receive(data: unknown) {
    this.onmessage?.(new MessageEvent("message", { data }));
  }
}

describe("workspace ownership broadcast transport", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    FakeBroadcastChannel.instances = [];
  });

  it("broadcasts only a generic ownership change notification", () => {
    vi.stubGlobal("BroadcastChannel", FakeBroadcastChannel);

    const unsubscribe = subscribeToOwnershipChanges(vi.fn());

    try {
      broadcastOwnershipChange();

      const channel = FakeBroadcastChannel.instances[0];

      expect(channel.name).toBe("nexaflow-workspace-ownership-v1");

      expect(channel.postMessage).toHaveBeenCalledExactlyOnceWith({
        type: "WORKSPACE_OWNERSHIP_CHANGED",
      });
    } finally {
      unsubscribe();
    }
  });

  it("ignores unrelated and malformed messages", () => {
    vi.stubGlobal("BroadcastChannel", FakeBroadcastChannel);

    const listener = vi.fn();
    const unsubscribe = subscribeToOwnershipChanges(listener);

    try {
      const channel = FakeBroadcastChannel.instances[0];

      for (const message of [
        null,
        "WORKSPACE_OWNERSHIP_CHANGED",
        {},
        { type: "SESSION_ENDED" },
        { type: "Owner" },
      ]) {
        channel.receive(message);
      }

      expect(listener).not.toHaveBeenCalled();

      channel.receive({
        type: "WORKSPACE_OWNERSHIP_CHANGED",
      });

      expect(listener).toHaveBeenCalledOnce();
    } finally {
      unsubscribe();
    }
  });

  it("closes the transport after the last subscriber leaves", () => {
    vi.stubGlobal("BroadcastChannel", FakeBroadcastChannel);

    const first = subscribeToOwnershipChanges(vi.fn());
    const second = subscribeToOwnershipChanges(vi.fn());

    const channel = FakeBroadcastChannel.instances[0];

    first();
    expect(channel.close).not.toHaveBeenCalled();

    second();
    expect(channel.close).toHaveBeenCalledOnce();
  });
});
