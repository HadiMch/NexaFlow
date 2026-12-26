import { describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";

import AccountProfilePhotoPanel from "../AccountProfilePhotoPanel";
import type { AccountProfile } from "../../../types/account";

const profile = {
  id: "account-1",
  firstName: "Test",
  lastName: "User",
  displayName: "Test User",
  email: "account@example.com",
  hasProfilePhoto: false,
} as AccountProfile;

describe("Account profile photo preview", () => {
  it("displays initials when no photo exists", () => {
    render(
      <AccountProfilePhotoPanel
        profile={profile}
        saving={false}
        onSave={vi.fn()}
      />,
    );

    expect(screen.getByLabelText("Profile initials"))
      .toHaveTextContent("TU");
  });

  it("disables enlargement when no photo exists", () => {
    render(
      <AccountProfilePhotoPanel
        profile={profile}
        saving={false}
        onSave={vi.fn()}
      />,
    );

    expect(screen.getByRole("button", {
      name: "Enlarge profile photo",
    })).toBeDisabled();
  });
});
