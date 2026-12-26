import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import AiChatComposer from "../AiChatComposer";
import ChatMessageBubble from "../ChatMessageBubble";

describe("Compact AI Studio layout", () => {
  it("keeps suggested prompts collapsed by default", () => {
    render(
      <AiChatComposer
        messages={[]}
        input=""
        sending={false}
        error=""
        onInputChange={vi.fn()}
        onSend={vi.fn()}
      />,
    );

    expect(
      screen.queryByRole("region", {
        name: "Suggested prompts",
      }),
    ).toBeNull();
  });

  it("opens and closes suggestions on demand", async () => {
    const user = userEvent.setup();

    render(
      <AiChatComposer
        messages={[]}
        input=""
        sending={false}
        error=""
        onInputChange={vi.fn()}
        onSend={vi.fn()}
      />,
    );

    const trigger = screen.getByRole("button", {
      name: "Suggestions",
    });

    await user.click(trigger);

    expect(
      screen.getByRole("region", {
        name: "Suggested prompts",
      }),
    ).toBeTruthy();

    await user.keyboard("{Escape}");

    expect(
      screen.queryByRole("region", {
        name: "Suggested prompts",
      }),
    ).toBeNull();

    expect(document.activeElement).toBe(trigger);
  });

  it("places regeneration alongside the copy action", async () => {
    const user = userEvent.setup();
    const regenerate = vi.fn();

    render(
      <ChatMessageBubble
        message={{
          id: "assistant-1",
          role: "assistant",
          content: "Business insights",
          timestamp: new Date().toISOString(),
        }}
        onRegenerate={regenerate}
      />,
    );

    expect(
      screen.getByRole("button", {
        name: "Copy AI response",
      }),
    ).toBeTruthy();

    await user.click(
      screen.getByRole("button", {
        name: "Generate an alternative response",
      }),
    );

    expect(regenerate).toHaveBeenCalledTimes(1);
  });

  it("does not render regeneration when unavailable", () => {
    render(
      <ChatMessageBubble
        message={{
          id: "assistant-1",
          role: "assistant",
          content: "Earlier response",
          timestamp: new Date().toISOString(),
        }}
      />,
    );

    expect(
      screen.queryByRole("button", {
        name: "Generate an alternative response",
      }),
    ).toBeNull();
  });
});
