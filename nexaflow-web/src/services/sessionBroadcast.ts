type SessionEndListener = () => void;

interface SessionEndMessage {
  type: "SESSION_ENDED";
}

const CHANNEL_NAME = "nexaflow-auth-session-v1";
const listeners = new Set<SessionEndListener>();

let channel: BroadcastChannel | null = null;

function getChannel(): BroadcastChannel | null {
  if (typeof BroadcastChannel === "undefined") {
    return null;
  }

  if (channel) {
    return channel;
  }

  try {
    channel = new BroadcastChannel(CHANNEL_NAME);
    channel.onmessage = (event: MessageEvent<unknown>) => {
      const message = event.data;

      if (
        typeof message !== "object" || message === null || !("type" in message) || message.type !== "SESSION_ENDED") {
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

export function subscribeToSessionBroadcast(listener: SessionEndListener,): () => void {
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

export function broadcastSessionEnd(): void {
  const activeChannel = getChannel();

  if (!activeChannel) {
    return;
  }

  const message: SessionEndMessage = {
    type: "SESSION_ENDED",
  };

  try {
    activeChannel.postMessage(message);
  }
  catch {
    // Backend session validation remains authoritative.
  }
}
