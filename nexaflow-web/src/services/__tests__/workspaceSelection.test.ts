import { saveWorkspacePreference } from "../workspacePreferenceService";

vi.mock("../workspacePreferenceService", () => ({
  saveWorkspacePreference: vi.fn(),
}));

import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import type { AuthenticatedUser } from "../authService";

import {
  clearWorkspace,
  getWorkspaceId,
  getWorkspaceRevision,
  initializeWorkspace,
  selectWorkspace,
  selectWorkspaceAndPersist,
} from "../workspaceSelection";

const user: AuthenticatedUser = {
  sessionId: "1234567890abcdef1234567890abcdef", id: "user-123",
  email: "test@example.com",
  workspaces: [
    {
      id: "11111111-1111-4111-8111-111111111111",
      name: "Workspace A",
      role: "Owner",
    },
    {
      id: "22222222-2222-4222-8222-222222222222",
      name: "Workspace B",
      role: "Member",
    },
  ],
};

describe("Workspace selection security", () => {
  beforeEach(() => {
    localStorage.clear();
    clearWorkspace();
  });

  afterEach(() => {
    clearWorkspace();
    localStorage.clear();
  });

  it("selects an authorized workspace", () => {
    const selected = initializeWorkspace(user);

    expect(selected).toBe(user.workspaces[0].id);
    expect(getWorkspaceId()).toBe(selected);
  });

  it("rejects unauthorized workspace selection", () => {
    initializeWorkspace(user);

    expect(() =>
      selectWorkspace(user, "33333333-3333-4333-8333-333333333333"),
    ).toThrow("Workspace is not available to this user.");

    expect(getWorkspaceId()).toBe(user.workspaces[0].id);
  });

  it("restores only a currently authorized preference", () => {
    initializeWorkspace(user);
    selectWorkspace(user, user.workspaces[1].id);

    expect(initializeWorkspace(user)).toBe(user.workspaces[1].id);

    const reducedMembership: AuthenticatedUser = {
      ...user,
      workspaces: [user.workspaces[0]],
    };

    expect(initializeWorkspace(reducedMembership)).toBe(user.workspaces[0].id);
  });

  it("rejects selection from another user session", () => {
    initializeWorkspace(user);

    const anotherUser: AuthenticatedUser = {
      ...user,
      id: "another-user",
    };

    expect(() => selectWorkspace(anotherUser, user.workspaces[1].id)).toThrow(
      "Workspace session mismatch.",
    );
  });

  it("clears active workspace on logout", () => {
    initializeWorkspace(user);

    clearWorkspace();

    expect(getWorkspaceId()).toBeNull();
  });

  it("fails closed when the user has no workspaces", () => {
    const userWithoutWorkspaces: AuthenticatedUser = {
      ...user,
      workspaces: [],
    };

    expect(initializeWorkspace(userWithoutWorkspaces)).toBeNull();

    expect(getWorkspaceId()).toBeNull();
  });

  it("restores the last workspace after logout and login", () => {
    initializeWorkspace(user);
    selectWorkspace(user, user.workspaces[1].id);

    const revision = getWorkspaceRevision();

    clearWorkspace();

    expect(getWorkspaceId()).toBeNull();
    expect(getWorkspaceRevision()).toBeGreaterThan(revision);
    expect(initializeWorkspace(user)).toBe(user.workspaces[1].id);
  });

  it("keeps workspace preferences isolated between accounts", () => {
    initializeWorkspace(user);
    selectWorkspace(user, user.workspaces[1].id);
    clearWorkspace();

    const anotherUser: AuthenticatedUser = {
      ...user,
      id: "another-user",
    };

    expect(initializeWorkspace(anotherUser)).toBe(user.workspaces[0].id);

    clearWorkspace();

    expect(initializeWorkspace(user)).toBe(user.workspaces[1].id);
  });

  it("replaces a preference when membership is revoked", () => {
    initializeWorkspace(user);
    selectWorkspace(user, user.workspaces[1].id);
    clearWorkspace();

    const reducedMembership: AuthenticatedUser = {
      ...user,
      workspaces: [user.workspaces[0]],
    };

    expect(initializeWorkspace(reducedMembership)).toBe(user.workspaces[0].id);

    clearWorkspace();

    expect(initializeWorkspace(user)).toBe(user.workspaces[0].id);
  });
});


describe("Server workspace preference", () => {
  beforeEach(() => {
    localStorage.clear();
    clearWorkspace();
  });

  afterEach(() => {
    clearWorkspace();
    localStorage.clear();
  });

  it("restores the server preference without browser storage", () => {
    const account = {
      ...user,
      preferredWorkspaceId: user.workspaces[1].id,
    };

    expect(initializeWorkspace(account)).toBe(
      user.workspaces[1].id,
    );
  });

  it("prioritizes the server preference on a new session", () => {
    initializeWorkspace(user);
    clearWorkspace();

    expect(initializeWorkspace({
      ...user,
      preferredWorkspaceId: user.workspaces[1].id,
    })).toBe(user.workspaces[1].id);
  });

  it("preserves the active selection during session refresh", () => {
    initializeWorkspace(user);
    selectWorkspace(user, user.workspaces[1].id);

    expect(initializeWorkspace({
      ...user,
      preferredWorkspaceId: user.workspaces[0].id,
    })).toBe(user.workspaces[1].id);
  });

  it("rejects an inaccessible server preference", () => {
    expect(initializeWorkspace({
      ...user,
      preferredWorkspaceId: user.workspaces[1].id,
      workspaces: [user.workspaces[0]],
    })).toBe(user.workspaces[0].id);
  });

  it("does not restore a preference without memberships", () => {
    expect(initializeWorkspace({
      ...user,
      preferredWorkspaceId: user.workspaces[1].id,
      workspaces: [],
    })).toBeNull();
  });
});

describe("Persisted workspace switching", () => {
  const save = vi.mocked(saveWorkspacePreference);

  beforeEach(() => {
    save.mockReset();
    localStorage.clear();
    clearWorkspace();
    initializeWorkspace(user);
  });

  afterEach(() => {
    clearWorkspace();
    localStorage.clear();
  });

  it("persists the preference before changing the selection", async () => {
    save.mockResolvedValue(undefined);

    await selectWorkspaceAndPersist(user, user.workspaces[1].id);

    expect(save).toHaveBeenCalledWith(user.workspaces[1].id);
    expect(getWorkspaceId()).toBe(user.workspaces[1].id);
  });

  it("preserves the selection when persistence fails", async () => {
    save.mockRejectedValue(new Error("Unavailable"));

    await expect(
      selectWorkspaceAndPersist(user, user.workspaces[1].id),
    ).rejects.toThrow("Unavailable");

    expect(getWorkspaceId()).toBe(user.workspaces[0].id);
  });

  it("does not persist an unauthorized workspace", async () => {
    await expect(
      selectWorkspaceAndPersist(user, "unauthorized"),
    ).rejects.toThrow();

    expect(save).not.toHaveBeenCalled();
  });

  it("rejects overlapping workspace switches", async () => {
    let complete!: () => void;

    save.mockReturnValue(
      new Promise<void>((resolve) => {
        complete = resolve;
      }),
    );

    const pending = selectWorkspaceAndPersist(
      user, user.workspaces[1].id,
    );

    try {
      await expect(
        selectWorkspaceAndPersist(user, user.workspaces[0].id),
      ).rejects.toThrow("already in progress");

      expect(getWorkspaceId()).toBe(user.workspaces[0].id);
    } finally {
      complete();
      await pending;
    }
  });

  it("cannot restore a workspace after logout", async () => {
    let complete!: () => void;

    save.mockReturnValue(
      new Promise<void>((resolve) => {
        complete = resolve;
      }),
    );

    const pending = selectWorkspaceAndPersist(
      user, user.workspaces[1].id,
    );

    clearWorkspace();

    complete();

    await expect(pending).rejects.toThrow("session changed");

    expect(getWorkspaceId()).toBeNull();
  });

  it("cannot change another account's active workspace", async () => {
    let complete!: () => void;

    save.mockReturnValue(
      new Promise<void>((resolve) => {
        complete = resolve;
      }),
    );

    const pending = selectWorkspaceAndPersist(
      user, user.workspaces[1].id,
    );

    clearWorkspace();

    initializeWorkspace({
      ...user,
      id: "different-account",
    });

    complete();

    await expect(pending).rejects.toThrow("session changed");

    expect(getWorkspaceId()).toBe(user.workspaces[0].id);
  });
});