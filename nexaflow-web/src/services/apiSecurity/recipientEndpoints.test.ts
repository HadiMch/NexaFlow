import { describe, expect, it } from "vitest";

import { isRecipientEndpoint } from "./recipientEndpoints";

describe("recipient endpoint classification", () => {
  it.each([
    "/workspace-invitations/id/preview",
    "/workspace-invitations/id/respond",
    "/workspace-ownership-transfers/id/accept",
    "/workspace-ownership-transfers/id/decline",
    "/workspace-ownership-transfers/id/accept?example=true",
  ])("recognizes recipient endpoint %s", (url) => {
    expect(isRecipientEndpoint(url)).toBe(true);
  });

  it.each([
    undefined,
    "",
    "/customers",
    "/workspaces/id/ownership-transfers",
    "/workspaces/id/ownership-transfers/pending",
    "/workspaces/id/ownership-transfers/transfer/cancel",
    "/workspace-ownership-transfers/id/cancel",
    "/workspace-ownership-transfers/id/accept/extra",
    "/workspace-ownership-transfers//accept",
    "https://example.com/workspace-ownership-transfers/id/accept",
  ])("does not exempt unrelated endpoint %s", (url) => {
    expect(isRecipientEndpoint(url)).toBe(false);
  });
});
