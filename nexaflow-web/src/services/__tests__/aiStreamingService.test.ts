import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from "vitest";

const mocks = vi.hoisted(() => ({
  post: vi.fn(),
  assertCurrent: vi.fn(),
}));

vi.mock("../api", () => ({
  default: {
    post: mocks.post,
  },
}));

vi.mock("../aiStreamingContext", () => ({
  captureAiStreamingContext: () => ({
    assertCurrent: mocks.assertCurrent,
  }),
}));

import {
  sendAiStreamingMessage,
} from "../aiStreamingService";

const request = {
  message: "Analyze inventory",
  requestId: "request-a",
};

const timestamp = "2026-12-16T00:00:00Z";

const turn = {
  conversationId: "conversation-a",
  title: "Inventory analysis",
  updatedAt: timestamp,
  userMessage: {
    id: "message-a",
    sequence: 1,
    role: "user",
    content: request.message,
    model: null,
    createdAt: timestamp,
  },
  assistantMessage: {
    id: "message-b",
    sequence: 2,
    role: "assistant",
    content: "Inventory summary",
    model: "test-model",
    createdAt: timestamp,
  },
};

function createStream(events: unknown[]) {
  const encoder = new TextEncoder();

  return new ReadableStream<Uint8Array>({
    start(controller) {
      for (const event of events) {
        controller.enqueue(
          encoder.encode(JSON.stringify(event) + "\n"),
        );
      }

      controller.close();
    },
  });
}

function respond(
  events: unknown[],
  contentType = "application/x-ndjson",
) {
  mocks.post.mockResolvedValue({
    data: createStream(events),
    headers: {
      "content-type": contentType,
    },
  });
}

describe("AI streaming lifecycle", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("delivers content and returns the persisted turn", async () => {
    respond([
      { type: "delta", content: "Inventory" },
      { type: "delta", content: " summary" },
      { type: "completed", turn },
    ]);

    const onDelta = vi.fn();

    const result = await sendAiStreamingMessage(
      "conversation-a",
      request,
      onDelta,
    );

    expect(result).toEqual(turn);

    expect(onDelta.mock.calls).toEqual([
      ["Inventory"],
      [" summary"],
    ]);

    expect(mocks.post).toHaveBeenCalledWith(
      "/ai-assistant/conversations/conversation-a/messages/stream",
      request,
      expect.objectContaining({
        adapter: "fetch",
        responseType: "stream",
        signal: expect.any(AbortSignal),
      }),
    );
  });

  it("rejects incomplete streams", async () => {
    respond([
      { type: "delta", content: "Partial" },
    ]);

    await expect(
      sendAiStreamingMessage(
        "conversation-a", request, vi.fn(),
      ),
    ).rejects.toMatchObject({
      code: "incomplete_response",
    });
  });

  it("rejects a completed turn from another conversation", async () => {
    respond([
      {
        type: "completed",
        turn: {
          ...turn,
          conversationId: "conversation-b",
        },
      },
    ]);

    await expect(
      sendAiStreamingMessage(
        "conversation-a", request, vi.fn(),
      ),
    ).rejects.toMatchObject({
      code: "conversation_mismatch",
    });
  });

  it("rejects unexpected response content types", async () => {
    respond([], "application/json");

    await expect(
      sendAiStreamingMessage(
        "conversation-a", request, vi.fn(),
      ),
    ).rejects.toMatchObject({
      code: "invalid_content_type",
    });
  });

  it("preserves sanitized server errors", async () => {
    respond([
      {
        type: "error",
        code: "provider_busy",
        message: "Please try again later.",
      },
    ]);

    await expect(
      sendAiStreamingMessage(
        "conversation-a", request, vi.fn(),
      ),
    ).rejects.toMatchObject({
      code: "provider_busy",
    });
  });

  it("does not send a request after cancellation", async () => {
    const controller = new AbortController();

    controller.abort();

    await expect(
      sendAiStreamingMessage(
        "conversation-a",
        request,
        vi.fn(),
        controller.signal,
      ),
    ).rejects.toMatchObject({
      name: "AbortError",
    });

    expect(mocks.post).not.toHaveBeenCalled();
  });

  it("rejects responses after a workspace change", async () => {
    respond([
      { type: "delta", content: "Private content" },
      { type: "completed", turn },
    ]);

    mocks.assertCurrent
      .mockImplementationOnce(() => undefined)
      .mockImplementationOnce(() => undefined)
      .mockImplementation(() => {
        throw new Error("Workspace changed");
      });

    const onDelta = vi.fn();

    await expect(
      sendAiStreamingMessage(
        "conversation-a", request, onDelta,
      ),
    ).rejects.toThrow("Workspace changed");

    expect(onDelta).not.toHaveBeenCalled();
  });

  it("cancels a stalled stream after a context change", async () => {
    vi.useFakeTimers();

    const cancel = vi.fn();

    mocks.post.mockResolvedValue({
      data: new ReadableStream<Uint8Array>({
        cancel,
      }),
      headers: {
        "content-type": "application/x-ndjson",
      },
    });

    const result = sendAiStreamingMessage(
      "conversation-a", request, vi.fn(),
    );

    const assertion = expect(result)
      .rejects.toThrow("Session changed");

    await vi.advanceTimersByTimeAsync(0);

    mocks.assertCurrent.mockImplementation(() => {
      throw new Error("Session changed");
    });

    await vi.advanceTimersByTimeAsync(500);

    await assertion;

    expect(cancel).toHaveBeenCalled();
  });
});
