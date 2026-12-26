import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useAiPersistentGeneration } from "../useAiPersistentGeneration";
import { aiConversationService } from "../../../services/aiConversationService";
import type { AiConversationTurn } from "../../../types/aiConversations";

vi.mock("../../../services/aiConversationService", () => ({
  aiConversationService: {
    send: vi.fn(),
  },
}));

const timestamp = "2026-12-16T00:00:00Z";

const turn: AiConversationTurn = {
  conversationId: "conversation-a",
  title: "Inventory analysis",
  updatedAt: timestamp,
  userMessage: {
    id: "message-a",
    sequence: 1,
    role: "user",
    content: "Analyze inventory",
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

describe("Persistent AI generation", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("returns the successfully persisted turn", async () => {
    const completed = vi.fn();

    vi.mocked(aiConversationService.send)
      .mockResolvedValue(turn);

    const { result } = renderHook(() =>
      useAiPersistentGeneration(completed),
    );

    act(() => {
      result.current.send(
        "conversation-a",
        "Analyze inventory",
      );
    });

    await waitFor(() => {
      expect(completed).toHaveBeenCalledWith(turn);
      expect(result.current.sending).toBe(false);
      expect(result.current.retryRequest).toBeNull();
    });
  });

  it("reuses the original request identifier when retrying", async () => {
    vi.mocked(aiConversationService.send)
      .mockRejectedValueOnce(new Error("Connection lost"))
      .mockResolvedValueOnce(turn);

    const { result } = renderHook(() =>
      useAiPersistentGeneration(vi.fn()),
    );

    act(() => {
      result.current.send(
        "conversation-a",
        "Analyze inventory",
      );
    });

    await waitFor(() => {
      expect(result.current.error).not.toBe("");
    });

    const original =
      vi.mocked(aiConversationService.send).mock.calls[0][1];

    act(() => {
      result.current.retry();
    });

    await waitFor(() => {
      expect(aiConversationService.send)
        .toHaveBeenCalledTimes(2);

      expect(result.current.retryRequest).toBeNull();
    });

    const retried =
      vi.mocked(aiConversationService.send).mock.calls[1][1];

    expect(retried).toEqual(original);
  });

  it("rejects a late response after stopping", async () => {
    const completed = vi.fn();

    let resolve!: (value: AiConversationTurn) => void;

    vi.mocked(aiConversationService.send)
      .mockReturnValue(
        new Promise((finish) => {
          resolve = finish;
        }),
      );

    const { result } = renderHook(() =>
      useAiPersistentGeneration(completed),
    );

    act(() => {
      result.current.send(
        "conversation-a",
        "Analyze inventory",
      );
    });

    const signal =
      vi.mocked(aiConversationService.send).mock.calls[0][2];

    act(() => {
      result.current.stop();
    });

    expect(signal?.aborted).toBe(true);
    expect(result.current.sending).toBe(false);

    await act(async () => {
      resolve(turn);
    });

    expect(completed).not.toHaveBeenCalled();
  });

  it("prevents concurrent submissions", async () => {
    let resolve!: (value: AiConversationTurn) => void;

    vi.mocked(aiConversationService.send)
      .mockReturnValue(
        new Promise((finish) => {
          resolve = finish;
        }),
      );

    const { result } = renderHook(() =>
      useAiPersistentGeneration(vi.fn()),
    );

    act(() => {
      result.current.send("conversation-a", "First");
      result.current.send("conversation-a", "Second");
    });

    expect(aiConversationService.send)
      .toHaveBeenCalledTimes(1);

    await act(async () => {
      resolve(turn);
    });
  });

  it("aborts generation when unmounted", async () => {
    const completed = vi.fn();

    let resolve!: (value: AiConversationTurn) => void;

    vi.mocked(aiConversationService.send)
      .mockReturnValue(
        new Promise((finish) => {
          resolve = finish;
        }),
      );

    const { result, unmount } = renderHook(() =>
      useAiPersistentGeneration(completed),
    );

    act(() => {
      result.current.send(
        "conversation-a",
        "Analyze inventory",
      );
    });

    const signal =
      vi.mocked(aiConversationService.send).mock.calls[0][2];

    unmount();

    expect(signal?.aborted).toBe(true);

    await act(async () => {
      resolve(turn);
    });

    expect(completed).not.toHaveBeenCalled();
  });
});
