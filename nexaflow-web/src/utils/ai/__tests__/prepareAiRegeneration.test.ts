import { describe, expect, it } from "vitest";
import type { AiConversationMessage } from "../../../types/aiConversations";
import { prepareAiRegeneration } from "../prepareAiRegeneration";

function createPair(): AiConversationMessage[] {
  return [
    {
      id: "user-1",
      sequence: 1,
      role: "user",
      content: "Analyze my inventory.",
      model: null,
      createdAt: new Date().toISOString(),
    },
    {
      id: "assistant-1",
      sequence: 2,
      role: "assistant",
      content: "Original response",
      model: "test-model",
      createdAt: new Date().toISOString(),
    },
  ];
}

describe("AI response regeneration", () => {
  it("reuses the original question", () => {
    const request = prepareAiRegeneration(createPair());

    expect(request?.message).toBe("Analyze my inventory.");
  });

  it("creates a new request identifier each time", () => {
    const first = prepareAiRegeneration(createPair());
    const second = prepareAiRegeneration(createPair());

    expect(first?.requestId).not.toBe(second?.requestId);
  });

  it("does not automatically enable workspace data", () => {
    const request = prepareAiRegeneration(createPair());

    expect(request?.includeBusinessContext).toBeUndefined();
  });

  it("respects explicit workspace data selection", () => {
    const request = prepareAiRegeneration(createPair(), true);

    expect(request?.includeBusinessContext).toBe(true);
  });

  it("rejects empty conversation history", () => {
    expect(prepareAiRegeneration([])).toBeNull();
  });

  it("rejects incomplete message pairs", () => {
    expect(
      prepareAiRegeneration(createPair().slice(0, 1)),
    ).toBeNull();
  });

  it("preserves the original conversation", () => {
    const messages = createPair();
    const before = JSON.stringify(messages);

    prepareAiRegeneration(messages);

    expect(JSON.stringify(messages)).toBe(before);
  });
});
