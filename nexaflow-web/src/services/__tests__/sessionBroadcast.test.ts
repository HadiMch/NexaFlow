import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  broadcastSessionEnd,
  subscribeToSessionBroadcast,
} from "../sessionBroadcast";

class MockBroadcastChannel {
  static instances: MockBroadcastChannel[] = [];

  readonly name: string;
  onmessage: ((event: MessageEvent<unknown>) => void) | null = null;

  postMessage = vi.fn();
  close = vi.fn();

  constructor(name: string) {
    this.name = name;
    MockBroadcastChannel.instances.push(this);
  }

  receive(data: unknown) {
    this.onmessage?.({ data } as MessageEvent<unknown>);
  }
}

describe("Session BroadcastChannel security", () => {
  const unsubscribers: Array<() => void> = [];

  beforeEach(() => {
    MockBroadcastChannel.instances = [];
    vi.stubGlobal("BroadcastChannel", MockBroadcastChannel);
  });

  afterEach(() => {
    for (const unsubscribe of unsubscribers.splice(0)) {
      unsubscribe();
    }

    vi.unstubAllGlobals();
    vi.clearAllMocks();
  });

  it("sends the correct session-ended message", () => {
    const unsubscribe = subscribeToSessionBroadcast(vi.fn());
    unsubscribers.push(unsubscribe);

    broadcastSessionEnd();

    const channel = MockBroadcastChannel.instances[0];

    expect(channel.name).toBe("nexaflow-auth-session-v1");

    expect(channel.postMessage).toHaveBeenCalledExactlyOnceWith({
      type: "SESSION_ENDED",
    });
  });

  it("notifies subscribers when another tab ends its session", () => {
    const listener = vi.fn();

    const unsubscribe = subscribeToSessionBroadcast(listener);
    unsubscribers.push(unsubscribe);

    const channel = MockBroadcastChannel.instances[0];

    channel.receive({ type: "SESSION_ENDED" });

    expect(listener).toHaveBeenCalledOnce();

    // Receiving a message must not broadcast it again.
    expect(channel.postMessage).not.toHaveBeenCalled();
  });

  it("ignores malformed or unexpected broadcast messages", () => {
    const listener = vi.fn();

    const unsubscribe = subscribeToSessionBroadcast(listener);
    unsubscribers.push(unsubscribe);

    const channel = MockBroadcastChannel.instances[0];

    channel.receive(null);
    channel.receive("SESSION_ENDED");
    channel.receive({});
    channel.receive({ type: "UNKNOWN_EVENT" });

    expect(listener).not.toHaveBeenCalled();
  });

  it("closes the channel after the last subscriber leaves", () => {
    const unsubscribe = subscribeToSessionBroadcast(vi.fn());

    const channel = MockBroadcastChannel.instances[0];

    unsubscribe();

    expect(channel.close).toHaveBeenCalledOnce();

    const listener = vi.fn();
    const unsubscribeNext = subscribeToSessionBroadcast(listener);
    unsubscribers.push(unsubscribeNext);

    expect(MockBroadcastChannel.instances).toHaveLength(2);
  });
});
