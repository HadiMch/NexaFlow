import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { act, render, screen, waitFor } from "@testing-library/react";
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
    requestDeletion: vi.fn(),
    restore: vi.fn(),
  },
}));

const refreshSession = vi.fn();

const ownerWorkspace = {
  id: "11111111-1111-4111-8111-111111111111",
  name: "Engineering",
  role: "Owner" as const,
  createdAt: "2026-11-23T10:00:00Z",
  lifecycleStatus: "Active" as const,
  deletionRequestedAt: null,
  purgeEligibleAt: null,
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
    render(<MemoryRouter><Workspaces /></MemoryRouter>);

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

    render(<MemoryRouter><Workspaces /></MemoryRouter>);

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

    render(<MemoryRouter><Workspaces /></MemoryRouter>);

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

  it("coalesces membership-triggered and mutation workspace reloads", async () => {
    const user = userEvent.setup();

    let currentUser = {
      sessionId: "1234567890abcdef1234567890abcdef",
      id: "test-user",
      email: "owner@example.com",
      workspaces: [ownerWorkspace],
    };

    const rerenderPage: { current?: () => void } = {};
    let completeRefresh: (() => void) | undefined;
    let resolveReload!: (items: Array<typeof ownerWorkspace>) => void;

    const reloadPromise = new Promise<Array<typeof ownerWorkspace>>(
      (resolve) => {
        resolveReload = resolve;
      },
    );

    vi.mocked(useAuth).mockImplementation(() => ({
      status: "authenticated",
      user: currentUser,
      refreshSession,
      login: vi.fn(),
      logout: vi.fn(),
    }));

    refreshSession.mockImplementation(
      () =>
        new Promise<void>((resolve) => {
          currentUser = {
            ...currentUser,
            workspaces: [{ ...ownerWorkspace, name: "Operations" }],
          };

          rerenderPage.current?.();
          completeRefresh = resolve;
        }),
    );

    vi.mocked(workspaceService.rename).mockResolvedValue({
      ...ownerWorkspace,
      name: "Operations",
    });

    const view = render(<MemoryRouter><Workspaces /></MemoryRouter>);
    rerenderPage.current = () => view.rerender(<MemoryRouter><Workspaces /></MemoryRouter>);

    await screen.findByText("Engineering");

    vi.mocked(workspaceService.getAll).mockClear();
    vi.mocked(workspaceService.getAll).mockImplementation(
      () => reloadPromise,
    );

    await user.click(screen.getByRole("button", { name: "Rename" }));

    const nameInput = screen.getByRole("textbox", {
      name: /New workspace name/i,
    });

    await user.clear(nameInput);
    await user.type(nameInput, "Operations");

    await user.click(screen.getByRole("button", { name: "Save" }));

    await waitFor(() => {
      expect(refreshSession).toHaveBeenCalledOnce();
      expect(workspaceService.getAll).toHaveBeenCalledOnce();
      expect(completeRefresh).toBeDefined();
    });

    await act(async () => {
      completeRefresh?.();
      await new Promise((resolve) => setTimeout(resolve, 0));
    });

    expect(workspaceService.getAll).toHaveBeenCalledOnce();

    await act(async () => {
      resolveReload([{ ...ownerWorkspace, name: "Operations" }]);
      await reloadPromise;
    });

    expect(await screen.findByText("Operations")).toBeInTheDocument();

    expect(
      await screen.findByText("Workspace renamed successfully."),
    ).toBeInTheDocument();

    expect(workspaceService.getAll).toHaveBeenCalledOnce();
  });
  it("does not display Rename controls for Members", async () => {
    vi.mocked(workspaceService.getAll).mockResolvedValue([
      { ...ownerWorkspace, role: "Member" },
    ]);

    render(<MemoryRouter><Workspaces /></MemoryRouter>);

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

      render(<MemoryRouter><Workspaces /></MemoryRouter>);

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

    render(<MemoryRouter><Workspaces /></MemoryRouter>);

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

    render(<MemoryRouter><Workspaces /></MemoryRouter>);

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

    render(<MemoryRouter><Workspaces /></MemoryRouter>);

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


  it("requires owner confirmation before requesting workspace deletion", async () => {
    const user = userEvent.setup();

    const pendingWorkspace = {
      ...ownerWorkspace,
      lifecycleStatus: "PendingDeletion" as const,
      deletionRequestedAt: "2026-12-06T10:00:00Z",
      purgeEligibleAt: "2027-01-05T10:00:00Z",
    };

    vi.mocked(workspaceService.requestDeletion).mockResolvedValue({
      workspaceId: ownerWorkspace.id,
      deletionRequestedAt: pendingWorkspace.deletionRequestedAt!,
      purgeEligibleAt: pendingWorkspace.purgeEligibleAt!,
    });

    vi.mocked(workspaceService.getAll)
      .mockResolvedValueOnce([ownerWorkspace])
      .mockResolvedValueOnce([pendingWorkspace]);

    render(<MemoryRouter><Workspaces /></MemoryRouter>);

    await screen.findByText("Engineering");

    await user.click(screen.getByRole("button", {
      name: "Delete workspace",
    }));

    expect(screen.getByText(
      "The workspace enters a 30-day recovery period.",
    )).toBeInTheDocument();

    expect(workspaceService.requestDeletion).not.toHaveBeenCalled();

    await user.click(screen.getByRole("button", {
      name: "Confirm deletion",
    }));

    await waitFor(() => {
      expect(workspaceService.requestDeletion).toHaveBeenCalledWith(
        ownerWorkspace.id,
      );
    });

    expect(await screen.findByText("Pending deletion")).toBeInTheDocument();
    expect(await screen.findByText(
      "Workspace deletion requested. You can restore it during the recovery period.",
    )).toBeInTheDocument();

    expect(refreshSession).toHaveBeenCalledTimes(1);
  });

  it("preserves deletion confirmation when the deletion request fails", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceService.requestDeletion).mockRejectedValueOnce(
      new Error("Deletion failed"),
    );

    render(<MemoryRouter><Workspaces /></MemoryRouter>);

    await screen.findByText("Engineering");

    await user.click(screen.getByRole("button", {
      name: "Delete workspace",
    }));

    await user.click(screen.getByRole("button", {
      name: "Confirm deletion",
    }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Unable to request workspace deletion.",
    );

    expect(screen.getByRole("button", {
      name: "Confirm deletion",
    })).toBeInTheDocument();

    expect(screen.getByText("Engineering")).toBeInTheDocument();
  });

  it("does not display deletion controls for Members", async () => {
    vi.mocked(workspaceService.getAll).mockResolvedValue([
      { ...ownerWorkspace, role: "Member" },
    ]);

    render(<MemoryRouter><Workspaces /></MemoryRouter>);

    await screen.findByText("Engineering");

    expect(screen.queryByRole("button", {
      name: "Delete workspace",
    })).not.toBeInTheDocument();

    expect(screen.queryByRole("button", {
      name: "Confirm deletion",
    })).not.toBeInTheDocument();
  });

  it("allows an Owner to restore a pending workspace and refreshes the list", async () => {
    const user = userEvent.setup();

    const pendingWorkspace = {
      ...ownerWorkspace,
      lifecycleStatus: "PendingDeletion" as const,
      deletionRequestedAt: "2026-12-06T10:00:00Z",
      purgeEligibleAt: "2027-01-05T10:00:00Z",
    };

    vi.mocked(workspaceService.restore).mockResolvedValue({
      workspaceId: ownerWorkspace.id,
      restoredAt: "2026-12-06T11:00:00Z",
    });

    vi.mocked(workspaceService.getAll)
      .mockResolvedValueOnce([pendingWorkspace])
      .mockResolvedValueOnce([ownerWorkspace]);

    render(<MemoryRouter><Workspaces /></MemoryRouter>);

    expect(await screen.findByText("Pending deletion")).toBeInTheDocument();

    await user.click(screen.getByRole("button", {
      name: "Restore workspace",
    }));

    await waitFor(() => {
      expect(workspaceService.restore).toHaveBeenCalledWith(
        ownerWorkspace.id,
      );
    });

    expect(await screen.findByText("Engineering")).toBeInTheDocument();

    expect(await screen.findByText(
      "Workspace restored successfully.",
    )).toBeInTheDocument();

    expect(refreshSession).toHaveBeenCalledTimes(1);
    expect(workspaceService.getAll).toHaveBeenCalledTimes(2);
  });

  it("displays an error when restoring a workspace fails", async () => {
    const user = userEvent.setup();

    const pendingWorkspace = {
      ...ownerWorkspace,
      lifecycleStatus: "PendingDeletion" as const,
      deletionRequestedAt: "2026-12-06T10:00:00Z",
      purgeEligibleAt: "2027-01-05T10:00:00Z",
    };

    vi.mocked(workspaceService.getAll).mockResolvedValue([
      pendingWorkspace,
    ]);

    vi.mocked(workspaceService.restore).mockRejectedValueOnce(
      new Error("Restoration failed"),
    );

    render(<MemoryRouter><Workspaces /></MemoryRouter>);

    await screen.findByText("Pending deletion");

    await user.click(screen.getByRole("button", {
      name: "Restore workspace",
    }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Unable to restore workspace. The recovery period may have expired.",
    );

    expect(screen.getByRole("button", {
      name: "Restore workspace",
    })).toBeInTheDocument();

    expect(workspaceService.getAll).toHaveBeenCalledTimes(1);
  });});
