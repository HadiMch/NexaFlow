import { describe, expect, it } from "vitest";

import {
  getEligibleOwnershipRecipients,
  canRespondToOwnershipTransfer,
  canCancelOwnershipTransfer,
} from "../workspaceOwnershipTransferPermissions";

import type { WorkspaceMember } from "../../services/workspaceService";

const now = Date.parse("2026-12-01T12:00:00Z");

const members: WorkspaceMember[] = [
  {
    userId: "owner",
    email: "owner@example.com",
    role: "Owner",
    joinedAt: "",
  },
  {
    userId: "admin",
    email: "admin@example.com",
    role: "Admin",
    joinedAt: "",
  },
  {
    userId: "member",
    email: "member@example.com",
    role: "Member",
    joinedAt: "",
  },
];

const transfer = {
  id: "transfer",
  workspaceId: "workspace",
  workspaceName: "Example",
  requestedByUserId: "owner",
  recipientUserId: "member",
  createdAt: "2026-12-01T10:00:00Z",
  expiresAt: "2026-12-02T10:00:00Z",
  isExpired: false,
};

describe("ownership transfer permissions", () => {
  it("allows an owner to select members and administrators", () => {
    expect(
      getEligibleOwnershipRecipients(members, "owner", "Owner"),
    ).toEqual([members[1], members[2]]);
  });

  it.each(["Admin", "Member"] as const)(
    "prevents %s from selecting recipients",
    (role) => {
      expect(
        getEligibleOwnershipRecipients(members, "member", role),
      ).toEqual([]);
    },
  );

  it.each(["Admin", "Member"] as const)(
    "allows the designated recipient with role %s",
    (role) => {
      expect(
        canRespondToOwnershipTransfer(transfer, "member", role, now),
      ).toBe(true);
    },
  );

  it("rejects unrelated members", () => {
    expect(
      canRespondToOwnershipTransfer(
        transfer, "unrelated", "Member", now,
      ),
    ).toBe(false);
  });

  it("rejects expired transfers", () => {
    expect(
      canRespondToOwnershipTransfer(
        { ...transfer, isExpired: true }, "member", "Member", now,
      ),
    ).toBe(false);
  });

  it("checks expiration against the current time", () => {
    expect(
      canRespondToOwnershipTransfer(
        transfer, "member", "Member",
        Date.parse(transfer.expiresAt),
      ),
    ).toBe(false);
  });

  it("rejects invalid expiration timestamps", () => {
    expect(
      canRespondToOwnershipTransfer(
        { ...transfer, expiresAt: "invalid" },
        "member", "Member", now,
      ),
    ).toBe(false);
  });

  it.each(["Owner", "Admin", "Member"] as const)(
    "restricts cancellation permissions for %s",
    (role) => {
      expect(canCancelOwnershipTransfer(role)).toBe(role === "Owner");
    },
  );
});
