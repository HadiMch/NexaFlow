import {
  cleanup,
  fireEvent,
  render,
  screen,
  waitFor,
} from "@testing-library/react";

import { MemoryRouter } from "react-router";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import AppLayout from "../AppLayout";

const viewport = vi.hoisted(() => ({
  desktop: false,
}));

vi.mock("../../../hooks/useDesktopNavigation", () => ({
  default: () => viewport.desktop,
}));

vi.mock("../Topbar", () => ({
  default: ({ onOpenMenu }: { onOpenMenu: () => void }) => (
    <button type="button" onClick={onOpenMenu}>
      Open menu
    </button>
  ),
}));

const STORAGE_KEY = "nexaflow-sidebar-collapsed";

function renderLayout() {
  return render(
    <MemoryRouter>
      <AppLayout />
    </MemoryRouter>,
  );
}

function openMenu() {
  const trigger = screen.getByRole("button", {
    name: "Open menu",
  });

  trigger.focus();
  fireEvent.click(trigger);

  return trigger;
}

describe("AppLayout sidebar lifecycle", () => {
  beforeEach(() => {
    localStorage.removeItem(STORAGE_KEY);
    viewport.desktop = false;
    document.body.style.overflow = "";
  });

  afterEach(() => {
    cleanup();
    localStorage.removeItem(STORAGE_KEY);
    document.body.style.overflow = "";
  });

  it("restores the saved collapse preference", () => {
    viewport.desktop = true;
    localStorage.setItem(STORAGE_KEY, "true");

    renderLayout();

    expect(
      screen.getByRole("button", { name: "Expand sidebar" }),
    ).toBeInTheDocument();
  });

  it("persists collapse and expansion changes", () => {
    viewport.desktop = true;

    renderLayout();

    fireEvent.click(
      screen.getByRole("button", { name: "Collapse sidebar" }),
    );

    expect(localStorage.getItem(STORAGE_KEY)).toBe("true");

    fireEvent.click(
      screen.getByRole("button", { name: "Expand sidebar" }),
    );

    expect(localStorage.getItem(STORAGE_KEY)).toBe("false");
  });

  it("opens mobile navigation as a modal", () => {
    renderLayout();
    openMenu();

    expect(
      screen.getByRole("dialog", { name: "Primary navigation" }),
    ).toHaveAttribute("aria-modal", "true");
  });

  it("locks background scrolling while navigation is open", () => {
    renderLayout();
    openMenu();

    expect(document.body.style.overflow).toBe("hidden");

    fireEvent.click(
      screen.getByRole("button", { name: "Close menu" }),
    );

    expect(document.body.style.overflow).toBe("");
  });

  it("blocks background interaction while navigation is open", () => {
    renderLayout();

    const trigger = openMenu();

    expect(trigger.closest("[inert]")).not.toBeNull();

    fireEvent.click(
      screen.getByRole("button", { name: "Close menu" }),
    );

    expect(trigger.closest("[inert]")).toBeNull();
  });

  it("moves focus into mobile navigation", () => {
    renderLayout();
    openMenu();

    expect(
      screen.getByRole("button", { name: "Close menu" }),
    ).toHaveFocus();
  });

  it("restores trigger focus after Escape", async () => {
    renderLayout();

    const trigger = openMenu();

    fireEvent.keyDown(window, { key: "Escape" });

    await waitFor(() => {
      expect(trigger).toHaveFocus();
    });

    expect(document.body.style.overflow).toBe("");
  });

  it("contains keyboard focus inside open mobile navigation", () => {
    renderLayout();
    openMenu();

    const sidebar = screen.getByRole("dialog");
    const first = screen.getByRole("button", {
      name: "Close menu",
    });

    const links = Array.from(
      sidebar.querySelectorAll<HTMLAnchorElement>("a[href]"),
    );

    const last = links[links.length - 1]!;

    const visible = [first, ...links];

    for (const element of visible) {
      vi.spyOn(element, "getClientRects").mockReturnValue(
        [{ width: 20, height: 20 }] as unknown as DOMRectList,
      );
    }

    try {
      last.focus();
      fireEvent.keyDown(window, { key: "Tab" });

      expect(first).toHaveFocus();

      fireEvent.keyDown(window, {
        key: "Tab",
        shiftKey: true,
      });

      expect(last).toHaveFocus();
    } finally {
      vi.restoreAllMocks();
    }
  });

  it("closes mobile navigation when the overlay is selected", () => {
    renderLayout();
    openMenu();

    fireEvent.click(
      screen.getByRole("button", {
        name: "Close navigation",
      }),
    );

    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(document.body.style.overflow).toBe("");
  });

  it("restores existing body overflow after unmount", () => {
    document.body.style.overflow = "auto";

    const view = renderLayout();
    openMenu();

    expect(document.body.style.overflow).toBe("hidden");

    view.unmount();

    expect(document.body.style.overflow).toBe("auto");
  });

  it("releases the mobile scroll lock at desktop width", async () => {
    const view = renderLayout();
    openMenu();

    viewport.desktop = true;

    view.rerender(
      <MemoryRouter>
        <AppLayout />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(document.body.style.overflow).toBe("");
    });

    expect(
      screen.queryByRole("dialog"),
    ).not.toBeInTheDocument();
  });
});
