import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { afterEach, describe, expect, it, vi } from "vitest";

import Sidebar from "../Sidebar";
import { navigationItems } from "../../../config/navigation";

const viewport = vi.hoisted(() => ({
  desktop: true,
}));

vi.mock("../../../hooks/useDesktopNavigation", () => ({
  default: () => viewport.desktop,
}));

function renderSidebar(
  collapsed = false,
  mobileOpen = false,
  path = "/",
) {
  const onToggleCollapse = vi.fn();
  const onCloseMobile = vi.fn();

  const view = render(
    <MemoryRouter initialEntries={[path]}>
      <Sidebar
        collapsed={collapsed}
        mobileOpen={mobileOpen}
        onToggleCollapse={onToggleCollapse}
        onCloseMobile={onCloseMobile}
      />
    </MemoryRouter>,
  );

  return { ...view, onToggleCollapse, onCloseMobile };
}

afterEach(() => {
  cleanup();
  viewport.desktop = true;
});

describe("Sidebar navigation", () => {
  it("renders every configured navigation destination", () => {
    renderSidebar();

    for (const item of navigationItems) {
      expect(
        screen.getByRole("link", { name: item.name }),
      ).toHaveAttribute("href", item.path);
    }
  });

  it("identifies the current page", () => {
    renderSidebar(false, false, "/customers");

    const current = navigationItems.find(
      (item) => item.path === "/customers",
    )!;

    expect(
      screen.getByRole("link", { name: current.name }),
    ).toHaveAttribute("aria-current", "page");
  });

  it("preserves accessible labels in collapsed mode", () => {
    renderSidebar(true);

    for (const item of navigationItems) {
      const link = screen.getByRole("link", { name: item.name });

      expect(link).toHaveAttribute("title", item.name);
    }
  });

  it("requests collapse when the expanded control is selected", () => {
    const { onToggleCollapse } = renderSidebar();

    fireEvent.click(
      screen.getByRole("button", { name: "Collapse sidebar" }),
    );

    expect(onToggleCollapse).toHaveBeenCalledOnce();
  });

  it("requests expansion when collapsed", () => {
    const { onToggleCollapse } = renderSidebar(true);

    fireEvent.click(
      screen.getByRole("button", { name: "Expand sidebar" }),
    );

    expect(onToggleCollapse).toHaveBeenCalledOnce();
  });

  it("makes closed mobile navigation inert", () => {
    viewport.desktop = false;

    const { container } = renderSidebar();

    const sidebar = container.querySelector("#nexaflow-sidebar");

    expect(sidebar).toHaveAttribute("inert");
    expect(sidebar).toHaveAttribute("aria-hidden", "true");
  });

  it("makes open mobile navigation accessible", () => {
    viewport.desktop = false;

    const { container } = renderSidebar(false, true);

    const sidebar = container.querySelector("#nexaflow-sidebar");

    expect(sidebar).not.toHaveAttribute("inert");
    expect(sidebar).not.toHaveAttribute("aria-hidden");
  });

  it("closes mobile navigation when a destination is selected", () => {
    viewport.desktop = false;

    const { onCloseMobile } = renderSidebar(false, true);

    fireEvent.click(
      screen.getByRole("link", {
        name: navigationItems[0].name,
      }),
    );

    expect(onCloseMobile).toHaveBeenCalledOnce();
  });

  it("closes mobile navigation through the close button", () => {
    viewport.desktop = false;

    const { onCloseMobile } = renderSidebar(false, true);

    fireEvent.click(
      screen.getByRole("button", { name: "Close menu" }),
    );

    expect(onCloseMobile).toHaveBeenCalledOnce();
  });
});
