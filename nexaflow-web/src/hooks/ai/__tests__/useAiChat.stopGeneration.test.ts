import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useAiChat } from "../useAiChat";
import { aiAssistantService } from "../../../services/aiAssistantService";
import type { AiChatResponse } from "../../../types/aiAssistant";

vi.mock("../../../services/aiAssistantService", () => ({
  aiAssistantService: {
    sendMessage: vi.fn(),
  },
}));

describe("AI Studio stop generation", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("aborts the pending request and ignores its eventual response", async () => {
    let resolve!: (value: AiChatResponse) => void;

    vi.mocked(aiAssistantService.sendMessage)
      .mockReturnValueOnce(
        new Promise<AiChatResponse>((complete) => {
          resolve = complete;
        }),
      );

    const { result } = renderHook(() => useAiChat());

    let request!: Promise<void>;

    act(() => {
      request = result.current.sendMessage("Analyze my business");
    });

    expect(result.current.sending).toBe(true);

    const signal = vi.mocked(aiAssistantService.sendMessage)
      .mock.calls[0][2];

    act(() => {
      result.current.stopGeneration();
    });

    expect(signal?.aborted).toBe(true);
    expect(result.current.sending).toBe(false);
    expect(result.current.error).toBe("");

    await act(async () => {
      resolve({
        reply: "Late response",
        source: "test",
        generatedAt: "2026-12-16T00:00:00Z",
      });

      await request;
    });

    expect(JSON.stringify(result.current.messages))
      .not.toContain("Late response");
  });
});
