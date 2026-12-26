import { renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useAiConversationCapabilities } from "../useAiConversationCapabilities";
import { aiConversationService } from "../../../services/aiConversationService";

vi.mock("../../../services/aiConversationService", () => ({
  aiConversationService: {
    capabilities: vi.fn(),
  },
}));

describe("AI conversation capabilities", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it.each([
    [false, false, false, false, false],
    [false, false, true, false, false],
    [false, true, false, false, false],
    [false, true, true, false, false],
    [true, false, false, false, false],
    [true, false, true, false, true],
    [true, true, false, true, false],
    [true, true, true, true, true],
  ])(
    "resolves capabilities: persistent=%s streaming=%s businessContext=%s",
    async (persistent, streaming, businessContext, expectedStreaming, expectedBusinessContext) => {
      vi.mocked(aiConversationService.capabilities).mockResolvedValue({
        persistentConversations: persistent,
        streaming,
        businessContext,
      });

      const { result } = renderHook(() =>
        useAiConversationCapabilities(),
      );

      await waitFor(() => {
        expect(result.current.availability).not.toBe("loading");
      });

      expect(result.current.availability).toBe(
        persistent ? "available" : "disabled",
      );

      expect(result.current.streaming).toBe(expectedStreaming);
      expect(result.current.businessContext).toBe(expectedBusinessContext);
    },
  );

  it("starts in loading state", () => {
    vi.mocked(aiConversationService.capabilities).mockReturnValue(
      new Promise(() => {}),
    );

    const { result } = renderHook(() =>
      useAiConversationCapabilities(),
    );

    expect(result.current).toEqual({
      availability: "loading",
      streaming: false,
      businessContext: false,
    });
  });

  it("handles unavailable capability endpoint", async () => {
    vi.mocked(aiConversationService.capabilities).mockRejectedValue(
      new Error("Network failure"),
    );

    const { result } = renderHook(() =>
      useAiConversationCapabilities(),
    );

    await waitFor(() => {
      expect(result.current.availability).toBe("unavailable");
    });

    expect(result.current.streaming).toBe(false);
    expect(result.current.businessContext).toBe(false);
  });

  it("aborts the request when unmounted", () => {
    vi.mocked(aiConversationService.capabilities).mockReturnValue(
      new Promise(() => {}),
    );

    const { unmount } = renderHook(() =>
      useAiConversationCapabilities(),
    );

    const signal =
      vi.mocked(aiConversationService.capabilities).mock.calls[0][0];

    expect(signal).toBeInstanceOf(AbortSignal);
    expect(signal?.aborted).toBe(false);

    unmount();

    expect(signal?.aborted).toBe(true);
  });

  it("defaults missing businessContext to false", async () => {
    vi.mocked(aiConversationService.capabilities).mockResolvedValue({
      persistentConversations: true,
      streaming: true,
    });

    const { result } = renderHook(() =>
      useAiConversationCapabilities(),
    );

    await waitFor(() => {
      expect(result.current.availability).toBe("available");
    });

    expect(result.current.streaming).toBe(true);
    expect(result.current.businessContext).toBe(false);
  });
});