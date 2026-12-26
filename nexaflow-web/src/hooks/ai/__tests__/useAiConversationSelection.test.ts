import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useAiConversationSelection } from "../useAiConversationSelection";
import { aiConversationService } from "../../../services/aiConversationService";

import type {
  AiConversationDetail,
} from "../../../types/aiConversations";

vi.mock("../../../services/aiConversationService", () => ({
  aiConversationService: {
    get: vi.fn(),
    create: vi.fn(),
    rename: vi.fn(),
    remove: vi.fn(),
  },
}));

const conversation: AiConversationDetail = {
  id: "conversation-a",
  title: "Inventory analysis",
  createdAt: "2026-12-16T00:00:00Z",
  updatedAt: "2026-12-16T00:00:00Z",
  messages: [],
};

describe("AI conversation selection", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("opens the requested conversation", async () => {
    vi.mocked(aiConversationService.get)
      .mockResolvedValue(conversation);

    const { result } = renderHook(() =>
      useAiConversationSelection(vi.fn()),
    );

    await act(async () => {
      await result.current.select(conversation.id);
    });

    expect(result.current.conversation).toEqual(conversation);
    expect(result.current.busy).toBe(false);
  });

  it("ignores a stale selection response", async () => {
    let resolveFirst!: (value: AiConversationDetail) => void;

    vi.mocked(aiConversationService.get)
      .mockReturnValueOnce(
        new Promise((resolve) => {
          resolveFirst = resolve;
        }),
      )
      .mockResolvedValueOnce({
        ...conversation,
        id: "conversation-b",
      });

    const { result } = renderHook(() =>
      useAiConversationSelection(vi.fn()),
    );

    let first!: Promise<void>;

    act(() => {
      first = result.current.select("conversation-a");
    });

    await act(async () => {
      await result.current.select("conversation-b");
    });

    await act(async () => {
      resolveFirst(conversation);
      await first;
    });

    expect(result.current.conversation?.id)
      .toBe("conversation-b");
  });

  it("clears a successfully deleted active conversation", async () => {
    const refresh = vi.fn();

    vi.mocked(aiConversationService.get)
      .mockResolvedValue(conversation);

    vi.mocked(aiConversationService.remove)
      .mockResolvedValue(undefined);

    const { result } = renderHook(() =>
      useAiConversationSelection(refresh),
    );

    await act(async () => {
      await result.current.select(conversation.id);
    });

    await act(async () => {
      await result.current.remove(conversation.id);
    });

    expect(result.current.conversation).toBeNull();
    expect(refresh).toHaveBeenCalledTimes(1);
  });

  it("preserves selection when deletion fails", async () => {
    vi.mocked(aiConversationService.get)
      .mockResolvedValue(conversation);

    vi.mocked(aiConversationService.remove)
      .mockRejectedValue(new Error("Request failed"));

    const { result } = renderHook(() =>
      useAiConversationSelection(vi.fn()),
    );

    await act(async () => {
      await result.current.select(conversation.id);
    });

    await act(async () => {
      await result.current.remove(conversation.id);
    });

    expect(result.current.conversation).toEqual(conversation);
    expect(result.current.error).not.toBe("");
  });
});
