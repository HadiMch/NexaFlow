import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  captureWorkspaceInvitation,
  clearWorkspaceInvitation,
  getWorkspaceInvitation,
  getWorkspaceInvitationRevision,
  subscribeToWorkspaceInvitation,
  WORKSPACE_INVITATION_PATH,
} from "../workspaceInvitationVerificationSession";

const invitationId = "11111111-1111-4111-8111-111111111111";
const token = "A".repeat(43);
const credentials = { invitationId, token };

const fragment = `#invitationId=${invitationId}&token=${token}`;

function openInvitation(hash = fragment) {
  window.history.replaceState(
    null,
    "",
    `${WORKSPACE_INVITATION_PATH}${hash}`,
  );
}

describe("workspace invitation verification session", () => {
  beforeEach(() => {
    clearWorkspaceInvitation();
    window.history.replaceState(null, "", "/");
  });

  afterEach(() => {
    clearWorkspaceInvitation();
    window.history.replaceState(null, "", "/");
    vi.restoreAllMocks();
  });

  it("captures credentials and immediately scrubs the URL", () => {
    openInvitation();

    captureWorkspaceInvitation();

    expect(getWorkspaceInvitation()).toEqual(credentials);
    expect(window.location.hash).toBe("");
    expect(window.location.pathname)
      .toBe(WORKSPACE_INVITATION_PATH);
  });

  it("does not write credentials to browser storage", () => {
    const spy = vi.spyOn(Storage.prototype, "setItem");

    openInvitation();
    captureWorkspaceInvitation();

    expect(spy).not.toHaveBeenCalled();
  });

  it("preserves memory credentials on repeated capture", () => {
    openInvitation();

    captureWorkspaceInvitation();
    captureWorkspaceInvitation();

    expect(getWorkspaceInvitation()).toEqual(credentials);
  });

  it("rejects query-string credentials and scrubs the URL", () => {
    openInvitation(
      `?invitationId=${invitationId}&token=${token}`,
    );

    captureWorkspaceInvitation();

    expect(getWorkspaceInvitation()).toBeNull();
    expect(window.location.search).toBe("");
  });

  it("clears older credentials when a malformed link arrives", () => {
    openInvitation();
    captureWorkspaceInvitation();

    openInvitation("#invalid");
    captureWorkspaceInvitation();

    expect(getWorkspaceInvitation()).toBeNull();
    expect(window.location.hash).toBe("");
  });

  it("ignores fragments on unrelated routes", () => {
    window.history.replaceState(null, "", `/account${fragment}`);

    captureWorkspaceInvitation();

    expect(getWorkspaceInvitation()).toBeNull();
    expect(window.location.hash).toBe(fragment);
  });

  it("returns a defensive copy of credentials", () => {
    openInvitation();
    captureWorkspaceInvitation();

    const result = getWorkspaceInvitation();

    expect(result).not.toBeNull();

    result!.token = "modified";

    expect(getWorkspaceInvitation()).toEqual(credentials);
  });

  it("does not let stale operations clear newer credentials", () => {
    openInvitation();
    captureWorkspaceInvitation();

    clearWorkspaceInvitation({
      invitationId,
      token: "B".repeat(42) + "A",
    });

    expect(getWorkspaceInvitation()).toEqual(credentials);
  });

  it("clears matching credentials", () => {
    openInvitation();
    captureWorkspaceInvitation();

    clearWorkspaceInvitation(credentials);

    expect(getWorkspaceInvitation()).toBeNull();
  });

  it("notifies subscribers when credentials change", () => {
    const listener = vi.fn();
    const unsubscribe = subscribeToWorkspaceInvitation(listener);
    const initialRevision = getWorkspaceInvitationRevision();

    openInvitation();
    captureWorkspaceInvitation();

    expect(listener).toHaveBeenCalledOnce();
    expect(getWorkspaceInvitationRevision())
      .toBe(initialRevision + 1);

    unsubscribe();
    clearWorkspaceInvitation();

    expect(listener).toHaveBeenCalledOnce();
  });
});
