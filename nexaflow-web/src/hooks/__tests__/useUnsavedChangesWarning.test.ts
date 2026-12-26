import { describe, expect, it } from "vitest";
import { renderHook } from "@testing-library/react";

import useUnsavedChangesWarning from "../useUnsavedChangesWarning";

function attemptUnload() {
  const event = new Event("beforeunload", {
    cancelable: true,
  });

  window.dispatchEvent(event);

  return event.defaultPrevented;
}

describe("useUnsavedChangesWarning", () => {
  it("allows leaving when there are no unsaved changes", () => {
    renderHook(() => useUnsavedChangesWarning(false));

    expect(attemptUnload()).toBe(false);
  });

  it("protects unsaved changes", () => {
    renderHook(() => useUnsavedChangesWarning(true));

    expect(attemptUnload()).toBe(true);
  });

  it("removes protection after saving or resetting", () => {
    const { rerender } = renderHook(
      ({ dirty }) => useUnsavedChangesWarning(dirty),
      { initialProps: { dirty: true } },
    );

    expect(attemptUnload()).toBe(true);

    rerender({ dirty: false });

    expect(attemptUnload()).toBe(false);
  });

  it("removes protection when the account page unmounts", () => {
    const { unmount } = renderHook(
      () => useUnsavedChangesWarning(true),
    );

    unmount();

    expect(attemptUnload()).toBe(false);
  });
});
