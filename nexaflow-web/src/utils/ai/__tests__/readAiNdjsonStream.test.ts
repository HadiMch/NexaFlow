import { describe, expect, it } from "vitest";
import { readAiNdjsonStream } from "../readAiNdjsonStream";

function createStream(chunks: string[]) {
  const encoder = new TextEncoder();

  return new ReadableStream<Uint8Array>({
    start(controller) {
      for (const chunk of chunks) {
        controller.enqueue(encoder.encode(chunk));
      }

      controller.close();
    },
  });
}

async function collect(chunks: string[]) {
  const events = [];

  for await (const event of
    readAiNdjsonStream(createStream(chunks))) {
    events.push(event);
  }

  return events;
}

const completed = JSON.stringify({
  type: "completed",
  turn: {
    conversationId: "conversation-a",
    title: "Inventory analysis",
    updatedAt: "2026-12-16T00:00:00Z",
    userMessage: {
      id: "message-a",
      sequence: 1,
      role: "user",
      content: "Analyze inventory",
      model: null,
      createdAt: "2026-12-16T00:00:00Z",
    },
    assistantMessage: {
      id: "message-b",
      sequence: 2,
      role: "assistant",
      content: "Inventory summary",
      model: "test-model",
      createdAt: "2026-12-16T00:00:00Z",
    },
  },
}) + "\n";

describe("AI NDJSON streaming", () => {
  it("parses incremental response events", async () => {
    const events = await collect([
      '{"type":"delta","content":"Hello"}\n',
      '{"type":"delta","content":" world"}\n',
      completed,
    ]);

    expect(events).toHaveLength(3);
    expect(events[0]).toEqual({
      type: "delta",
      content: "Hello",
    });
    expect(events[2].type).toBe("completed");
  });

  it("supports events split across chunks", async () => {
    const events = await collect([
      '{"type":"del',
      'ta","content":"Hello"}',
      "\n",
      completed,
    ]);

    expect(events).toHaveLength(2);
  });

  it("rejects streams without a terminal event", async () => {
    await expect(
      collect(['{"type":"delta","content":"Partial"}\n']),
    ).rejects.toMatchObject({
      code: "incomplete_response",
    });
  });

  it("rejects unsupported event types", async () => {
    await expect(
      collect(['{"type":"unsupported"}\n']),
    ).rejects.toMatchObject({
      code: "invalid_event",
    });
  });

  it("rejects content following a terminal event", async () => {
    await expect(
      collect([
        completed,
        '{"type":"delta","content":"Unexpected"}\n',
      ]),
    ).rejects.toMatchObject({
      code: "invalid_sequence",
    });
  });

  it("recognizes terminal error events", async () => {
    const events = await collect([
      '{"type":"error","code":"timeout","message":"Timed out"}\n',
    ]);

    expect(events).toEqual([
      {
        type: "error",
        code: "timeout",
        message: "Timed out",
      },
    ]);
  });

  it("honors cancellation", async () => {
    const controller = new AbortController();

    controller.abort();

    const iterator = readAiNdjsonStream(
      createStream([completed]),
      controller.signal,
    );

    await expect(iterator.next()).rejects.toMatchObject({
      name: "AbortError",
    });
  });

  it("rejects incomplete persisted turns", async () => {
    const invalid = JSON.stringify({
      type: "completed",
      turn: {
        conversationId: "conversation-a",
        userMessage: {},
        assistantMessage: {},
      },
    }) + "\n";

    await expect(
      collect([invalid]),
    ).rejects.toMatchObject({
      code: "invalid_event",
    });
  });

  it("rejects incorrect message roles", async () => {
    const invalid = completed.replace(
      '"role":"assistant"',
      '"role":"user"',
    );

    await expect(
      collect([invalid]),
    ).rejects.toMatchObject({
      code: "invalid_event",
    });
  });

  it("rejects inconsistent message sequence numbers", async () => {
    const invalid = completed.replace(
      '"sequence":2',
      '"sequence":10',
    );

    await expect(
      collect([invalid]),
    ).rejects.toMatchObject({
      code: "invalid_event",
    });
  });
});
