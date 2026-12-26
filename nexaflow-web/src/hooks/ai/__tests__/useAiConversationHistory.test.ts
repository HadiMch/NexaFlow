import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useAiConversationHistory } from "../useAiConversationHistory";
import { aiConversationService } from "../../../services/aiConversationService";

vi.mock("../../../services/aiConversationService", () => ({
  aiConversationService: {
    list: vi.fn(),
  },
}));

describe("AI conversation history", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(aiConversationService.list).mockResolvedValue({
      items: [],
      hasMore: false,
      nextUpdatedAt: null,
      nextId: null,
    });
  });

  it("does not request history when disabled", () => {
    const { result } = renderHook(() =>
      useAiConversationHistory(false),
    );

    expect(result.current.items).toEqual([]);
    expect(aiConversationService.list).not.toHaveBeenCalled();
  });

  it("loads history when enabled", async () => {
    const { result } = renderHook(() =>
      useAiConversationHistory(true),
    );

    await waitFor(() => {
      expect(aiConversationService.list).toHaveBeenCalledTimes(1);
      expect(result.current.loading).toBe(false);
    });
  });

  it("does not cancel an unchanged search", async () => {
    const { result } = renderHook(() =>
      useAiConversationHistory(true),
    );

    await waitFor(() => {
      expect(aiConversationService.list).toHaveBeenCalledTimes(1);
    });

    const signal = vi.mocked(aiConversationService.list)
      .mock.calls[0][1];

    act(() => {
      result.current.setSearch("");
    });

    expect(signal?.aborted).toBe(false);
    expect(aiConversationService.list).toHaveBeenCalledTimes(1);
  });

  it("requests updated search results", async () => {
    const { result } = renderHook(() =>
      useAiConversationHistory(true),
    );

    await waitFor(() => {
      expect(aiConversationService.list).toHaveBeenCalledTimes(1);
    });

    act(() => {
      result.current.setSearch("Inventory");
    });

    await waitFor(() => {
      expect(aiConversationService.list).toHaveBeenLastCalledWith(
        expect.objectContaining({
          search: "Inventory",
          limit: 30,
        }),
        expect.any(AbortSignal),
      );
    });
  });
});
