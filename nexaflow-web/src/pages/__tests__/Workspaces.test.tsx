import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import Workspaces from "../Workspaces";
import { useAuth } from "../../context/AuthContext";
import { workspaceService } from "../../services/workspaceService";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

vi.mock("../../services/workspaceService", () => ({
  workspaceService: {
    getAll: vi.fn(),
    create: vi.fn(),
    rename: vi.fn(),
    getMembers: vi.fn(),
  },
}));

const refreshSession = vi.fn();

const ownerWorkspace = {
  id: "11111111-1111-4111-8111-111111111111",
  name: "Engineering",
  role: "Owner" as const,
  createdAt: "2026-11-23T10:00:00Z",
};

describe("Workspace Management page", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    refreshSession.mockResolvedValue(undefined);

    vi.mocked(useAuth).mockReturnValue({
      status: "authenticated",
      user: {
        sessionId: "1234567890abcdef1234567890abcdef", id: "test-user",
        email: "owner@example.com",
        workspaces: [ownerWorkspace],
      },
      refreshSession,
      login: vi.fn(),
      logout: vi.fn(),
    });

    vi.mocked(workspaceService.getAll)
      .mockResolvedValue([ownerWorkspace]);
  });

  it("loads the authenticated user's workspaces", async () => {
    render(<Workspaces />);

    expect(
      await screen.findByText("Engineering"),
    ).toBeInTheDocument();

    expect(screen.getByText("Your role: Owner")).toBeInTheDocument();

    expect(workspaceService.getAll).toHaveBeenCalledOnce();
  });

  it("creates a workspace and refreshes membership", async () => {
    const user = userEvent.setup();

    const created = {
      ...ownerWorkspace,
      id: "22222222-2222-4222-8222-222222222222",
      name: "Marketing",
    };

    vi.mocked(workspaceService.create).mockResolvedValue(created);

    vi.mocked(workspaceService.getAll)
      .mockResolvedValueOnce([ownerWorkspace])
      .mockResolvedValueOnce([ownerWorkspace, created]);

    render(<Workspaces />);

    await screen.findByText("Engineering");

    await user.type(
      screen.getByRole("textbox", { name: /Workspace name/i }),
      "  Marketing  ",
    );

    await user.click(screen.getByRole("button", { name: "Create" }));

    await waitFor(() => {
      expect(workspaceService.create).toHaveBeenCalledWith(
        "Marketing",
      );
    });

    await waitFor(() => {
      expect(refreshSession).toHaveBeenCalledOnce();
    });

    expect(await screen.findByText("Marketing")).toBeInTheDocument();
  });

  it("allows an Owner to rename a workspace", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceService.rename).mockResolvedValue({
      ...ownerWorkspace,
      name: "Operations",
    });

    vi.mocked(workspaceService.getAll)
      .mockResolvedValueOnce([ownerWorkspace])
      .mockResolvedValueOnce([
        { ...ownerWorkspace, name: "Operations" },
      ]);

    render(<Workspaces />);

    await screen.findByText("Engineering");

    await user.click(screen.getByRole("button", { name: "Rename" }));

    const nameInput = screen.getByRole("textbox", {
      name: /New workspace name/i,
    });

    await user.clear(nameInput);
    await user.type(nameInput, "Operations");

    await user.click(screen.getByRole("button", { name: "Save" }));

    await waitFor(() => {
      expect(workspaceService.rename).toHaveBeenCalledWith(
        ownerWorkspace.id,
        "Operations",
      );
    });

    expect(await screen.findByText("Operations")).toBeInTheDocument();
  });

  it("does not display Rename controls for Members", async () => {
    vi.mocked(workspaceService.getAll).mockResolvedValue([
      { ...ownerWorkspace, role: "Member" },
    ]);

    render(<Workspaces />);

    await screen.findByText("Engineering");

    expect(
      screen.queryByRole("button", { name: "Rename" }),
    ).not.toBeInTheDocument();
  });

  it.each(["Owner", "Admin"] as const)(
    "allows %s to view members",
    async (role) => {
      const user = userEvent.setup();

      vi.mocked(workspaceService.getAll).mockResolvedValue([
        { ...ownerWorkspace, role },
      ]);

      vi.mocked(workspaceService.getMembers).mockResolvedValue([
        {
          userId: "member-123",
          email: "member@example.com",
          role: "Member",
          joinedAt: "2026-11-23T10:00:00Z",
        },
      ]);

      render(<Workspaces />);

      await screen.findByText("Engineering");

      await user.click(
        screen.getByRole("button", { name: "View members" }),
      );

      expect(
        await screen.findByText("member@example.com"),
      ).toBeInTheDocument();

      expect(workspaceService.getMembers)
        .toHaveBeenCalledWith(ownerWorkspace.id);
    },
  );

  it("hides member management from Members", async () => {
    vi.mocked(workspaceService.getAll).mockResolvedValue([
      { ...ownerWorkspace, role: "Member" },
    ]);

    render(<Workspaces />);

    await screen.findByText("Engineering");

    expect(
      screen.queryByRole("button", { name: "View members" }),
    ).not.toBeInTheDocument();

    expect(workspaceService.getMembers).not.toHaveBeenCalled();
  });


  it("preserves successful creation when session refresh fails", async () => {
    const user = userEvent.setup();

    const created = {
      ...ownerWorkspace,
      id: "22222222-2222-4222-8222-222222222222",
      name: "Marketing",
    };

    vi.mocked(workspaceService.create).mockResolvedValue(created);

    vi.mocked(workspaceService.getAll)
      .mockResolvedValueOnce([ownerWorkspace])
      .mockResolvedValueOnce([ownerWorkspace, created]);

    refreshSession.mockRejectedValueOnce(new Error("Session refresh failed"));

    render(<Workspaces />);

    await screen.findByText("Engineering");

    const nameInput = screen.getByRole("textbox", {
      name: /Workspace name/i,
    });

    await user.type(nameInput, "Marketing");
    await user.click(screen.getByRole("button", { name: "Create" }));

    expect(await screen.findByText("Marketing")).toBeInTheDocument();

    expect(await screen.findByRole("alert")).toHaveTextContent(
      /created, but session or list synchronization failed/i,
    );

    expect(nameInput).toHaveValue("");

    expect(workspaceService.create).toHaveBeenCalledOnce();
  });

  it("preserves successful renaming when session refresh fails", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceService.rename).mockResolvedValue({
      ...ownerWorkspace,
      name: "Operations",
    });

    vi.mocked(workspaceService.getAll)
      .mockResolvedValueOnce([ownerWorkspace])
      .mockResolvedValueOnce([{ ...ownerWorkspace, name: "Operations" }]);

    refreshSession.mockRejectedValueOnce(new Error("Session refresh failed"));

    render(<Workspaces />);

    await screen.findByText("Engineering");

    await user.click(screen.getByRole("button", { name: "Rename" }));

    const nameInput = screen.getByRole("textbox", {
      name: /New workspace name/i,
    });

    await user.clear(nameInput);
    await user.type(nameInput, "Operations");

    await user.click(screen.getByRole("button", { name: "Save" }));

    expect(await screen.findByText("Operations")).toBeInTheDocument();

    expect(await screen.findByRole("alert")).toHaveTextContent(
      /renamed, but session or list synchronization failed/i,
    );

    expect(workspaceService.rename).toHaveBeenCalledOnce();
  });

});
