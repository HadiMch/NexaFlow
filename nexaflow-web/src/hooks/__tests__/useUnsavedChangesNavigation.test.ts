import { afterEach, describe, expect, it, vi } from "vitest";
import { cleanup, renderHook } from "@testing-library/react";

import useUnsavedChangesWarning from "../useUnsavedChangesWarning";

function clickLink(path: string, target = "", ctrlKey = false) {
  const link = document.createElement("a");

  link.href = path;
  link.target = target;

  document.body.appendChild(link);

  const event = new MouseEvent("click", {
    bubbles: true,
    cancelable: true,
    button: 0,
    ctrlKey,
  });

  let reachedLink = false;

  link.addEventListener("click", (event) => {
    reachedLink = true;
    event.preventDefault();
  });

  link.dispatchEvent(event);
  link.remove();

  return reachedLink;
}

describe("Account unsaved navigation protection", () => {
  afterEach(() => {
    cleanup();
    vi.restoreAllMocks();
  });

  it("blocks navigation when discard is declined", () => {
    const confirm = vi.spyOn(window, "confirm")
      .mockReturnValue(false);

    renderHook(() => useUnsavedChangesWarning(true));

    expect(clickLink("/inventory")).toBe(false);
    expect(confirm).toHaveBeenCalledTimes(1);
  });

  it("allows navigation when discard is accepted", () => {
    vi.spyOn(window, "confirm").mockReturnValue(true);

    renderHook(() => useUnsavedChangesWarning(true));

    expect(clickLink("/inventory")).toBe(true);
  });

  it("allows navigation without prompting when clean", () => {
    const confirm = vi.spyOn(window, "confirm");

    renderHook(() => useUnsavedChangesWarning(false));

    expect(clickLink("/inventory")).toBe(true);
    expect(confirm).not.toHaveBeenCalled();
  });

  it("allows links opened in another tab", () => {
    const confirm = vi.spyOn(window, "confirm");

    renderHook(() => useUnsavedChangesWarning(true));

    expect(clickLink("/inventory", "_blank")).toBe(true);
    expect(confirm).not.toHaveBeenCalled();
  });

  it("allows modified clicks", () => {
    const confirm = vi.spyOn(window, "confirm");

    renderHook(() => useUnsavedChangesWarning(true));

    expect(clickLink("/inventory", "", true)).toBe(true);
    expect(confirm).not.toHaveBeenCalled();
  });

  it("allows same-page links", () => {
    const confirm = vi.spyOn(window, "confirm");

    renderHook(() => useUnsavedChangesWarning(true));

    expect(clickLink(window.location.pathname + "#profile"))
      .toBe(true);

    expect(confirm).not.toHaveBeenCalled();
  });
});
