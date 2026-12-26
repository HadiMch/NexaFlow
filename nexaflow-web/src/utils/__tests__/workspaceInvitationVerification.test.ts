import { describe, expect, it } from "vitest";

import {
  parseWorkspaceInvitationFragment,
} from "../workspaceInvitationVerification";

const id = "12345678-1234-1234-1234-123456789abc";
const token = "A".repeat(43);

describe("parseWorkspaceInvitationFragment", () => {
  it("accepts valid credentials", () => {
    expect(
      parseWorkspaceInvitationFragment(
        `#invitationId=${id}&token=${token}`,
      ),
    ).toEqual({ invitationId: id, token });
  });

  it("normalizes uppercase invitation identifiers", () => {
    expect(
      parseWorkspaceInvitationFragment(
        `#invitationId=${id.toUpperCase()}&token=${token}`,
      ),
    ).toEqual({ invitationId: id, token });
  });

  it("accepts reversed parameter order", () => {
    expect(
      parseWorkspaceInvitationFragment(
        `#token=${token}&invitationId=${id}`,
      ),
    ).toEqual({ invitationId: id, token });
  });

  it.each([
    "",
    "#",
    `?invitationId=${id}&token=${token}`,
    `#invitationId=${id}`,
    `#token=${token}`,
    `#invitationId=invalid&token=${token}`,
    `#invitationId=00000000-0000-0000-0000-000000000000&token=${token}`,
    `#invitationId=${id}&token=${"A".repeat(42)}`,
    `#invitationId=${id}&token=${"A".repeat(44)}`,
    `#invitationId=${id}&token=${"A".repeat(42)}B`,
    `#invitationId=${id}&token=${"A".repeat(42)}=`,
    `#invitationId=${id}&token=${"A".repeat(42)}+`,
    `#invitationId=${id}&token=${token}&token=${token}`,
    `#invitationId=${id}&invitationId=${id}&token=${token}`,
    `#invitationId=${id}&token=${token}&extra=true`,
    `#invitationId=${id}&token=${"A".repeat(300)}`,
  ])("rejects invalid invitation fragments: %s", (fragment) => {
    expect(
      parseWorkspaceInvitationFragment(fragment),
    ).toBeNull();
  });
});
