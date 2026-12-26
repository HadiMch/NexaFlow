type Listener = () => void;

const CHANNEL_NAME = "nexaflow-workspace-ownership-v1";

const listeners = new Set<Listener>();

let channel: BroadcastChannel | null = null;

function getChannel(): BroadcastChannel | null {
  if (typeof BroadcastChannel === "undefined") {
    return null;
  }

  if (channel) return channel;

  try {
    channel = new BroadcastChannel(CHANNEL_NAME);

    channel.onmessage = (event: MessageEvent<unknown>) => {
      const message = event.data;

      if (
        typeof message !== "object" ||
        message === null ||
        !("type" in message) ||
        message.type !== "WORKSPACE_OWNERSHIP_CHANGED"
      ) {
        return;
      }

      for (const listener of listeners) {
        listener();
      }
    };

    return channel;
  } catch {
    return null;
  }
}

export function subscribeToOwnershipChanges(
  listener: Listener,
): () => void {
  listeners.add(listener);
  getChannel();

  return () => {
    listeners.delete(listener);

    if (listeners.size === 0) {
      channel?.close();
      channel = null;
    }
  };
}

export function broadcastOwnershipChange(): void {
  try {
    getChannel()?.postMessage({
      type: "WORKSPACE_OWNERSHIP_CHANGED",
    });
  } catch {
    // Backend authorization remains authoritative.
  }
}
