import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from "vitest";

import {
  cleanup,
  render,
  screen,
  waitFor,
} from "@testing-library/react";

import userEvent from "@testing-library/user-event";

import AccountProfilePhotoPanel from "../AccountProfilePhotoPanel";
import type { AccountProfile } from "../../../types/account";

vi.mock("../AccountProfileAvatar", () => ({
  default: ({
    initials,
    previewUrl,
  }: {
    initials: string;
    previewUrl?: string | null;
  }) => (
    <div data-testid="avatar">
      {previewUrl || initials}
    </div>
  ),
}));

vi.mock("../ProfilePhotoCropDialog", () => ({
  default: ({
    photo,
    onSave,
    onClose,
  }: {
    photo: File;
    onSave: (
      file: File,
      crop: { x: number; y: number; zoom: number },
    ) => void;
    onClose: () => void;
  }) => (
    <div role="dialog" aria-label="Adjust profile photo">
      <span>{photo.name}</span>
      <button
        type="button"
        onClick={() => onSave(
          new File(["cropped"], "profile-photo.jpg", {
            type: "image/jpeg",
          }),
          { x: 0, y: 0, zoom: 1.5 },
        )}
      >
        Apply crop
      </button>
      <button type="button" onClick={onClose}>
        Cancel crop
      </button>
    </div>
  ),
}));

const profile: AccountProfile = {
  id: "account-1",
  email: "account@example.com",
  displayName: "Test User",
  firstName: "Test",
  lastName: "User",
  emailConfirmed: true,
  createdAt: "2026-12-01T10:00:00Z",
  lastLoginAt: null,
  hasProfilePhoto: false,
  profilePhotoUpdatedAt: null,
};

describe("AccountProfilePhotoPanel", () => {
  const createObjectURL = vi.fn(() => "blob:photo-preview");
  const revokeObjectURL = vi.fn();

  beforeEach(() => {
    vi.clearAllMocks();

    vi.stubGlobal("URL", class extends URL {
      static createObjectURL = createObjectURL;
      static revokeObjectURL = revokeObjectURL;
    });
  });

  afterEach(() => {
    cleanup();
    vi.unstubAllGlobals();
  });

  it("displays initials without a saved photo", () => {
    render(
      <AccountProfilePhotoPanel
        profile={profile}
        saving={false}
        onSave={vi.fn()}
      />,
    );

    expect(screen.getByTestId("avatar")).toHaveTextContent("TU");

    expect(
      screen.getByRole("button", { name: "Choose photo" }),
    ).toBeEnabled();
  });

  it("previews a selected photo before saving", async () => {
    const user = userEvent.setup();
    const onSave = vi.fn().mockResolvedValue(true);

    render(
      <AccountProfilePhotoPanel
        profile={profile}
        saving={false}
        onSave={onSave}
      />,
    );

    const file = new File(["image"], "photo.png", {
      type: "image/png",
    });

    await user.upload(
      screen.getByLabelText("Select profile photo"),
      file,
    );

    expect(screen.getByRole("dialog", {
      name: "Adjust profile photo",
    })).toBeInTheDocument();

    expect(onSave).not.toHaveBeenCalled();

    await user.click(screen.getByRole("button", {
      name: "Apply crop",
    }));

    expect(screen.getByTestId("avatar"))
      .toHaveTextContent("blob:photo-preview");

    expect(onSave).not.toHaveBeenCalled();

    await user.click(
      screen.getByRole("button", { name: "Save photo" }),
    );

    expect(onSave).toHaveBeenCalledTimes(1);

    const uploaded = onSave.mock.calls[0][0] as File;

    expect(uploaded.name).toBe("profile-photo.jpg");
    expect(uploaded.type).toBe("image/jpeg");
    expect(uploaded).not.toBe(file);

    await waitFor(() => {
      expect(revokeObjectURL)
        .toHaveBeenCalledWith("blob:photo-preview");
    });
  });

  it("cancels a selected photo without uploading", async () => {
    const user = userEvent.setup();
    const onSave = vi.fn();

    render(
      <AccountProfilePhotoPanel
        profile={profile}
        saving={false}
        onSave={onSave}
      />,
    );

    await user.upload(
      screen.getByLabelText("Select profile photo"),
      new File(["image"], "photo.png", { type: "image/png" }),
    );

    await user.click(screen.getByRole("button", {
      name: "Apply crop",
    }));

    await user.click(
      screen.getByRole("button", { name: "Cancel" }),
    );

    expect(onSave).not.toHaveBeenCalled();

    expect(screen.getByTestId("avatar")).toHaveTextContent("TU");

    expect(revokeObjectURL)
      .toHaveBeenCalledWith("blob:photo-preview");
  });

  it("cancels cropping without preparing an upload", async () => {
    const user = userEvent.setup();
    const onSave = vi.fn();

    render(
      <AccountProfilePhotoPanel
        profile={profile}
        saving={false}
        onSave={onSave}
      />,
    );

    await user.upload(
      screen.getByLabelText("Select profile photo"),
      new File(["image"], "original.png", {
        type: "image/png",
      }),
    );

    await user.click(screen.getByRole("button", {
      name: "Cancel crop",
    }));

    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(screen.getByTestId("avatar")).toHaveTextContent("TU");
    expect(onSave).not.toHaveBeenCalled();
    expect(createObjectURL).not.toHaveBeenCalled();
  });

  it("readjusts the original image without uploading", async () => {
    const user = userEvent.setup();
    const onSave = vi.fn();

    render(
      <AccountProfilePhotoPanel
        profile={profile}
        saving={false}
        onSave={onSave}
      />,
    );

    await user.upload(
      screen.getByLabelText("Select profile photo"),
      new File(["image"], "original.png", {
        type: "image/png",
      }),
    );

    await user.click(screen.getByRole("button", {
      name: "Apply crop",
    }));

    await user.click(screen.getByRole("button", {
      name: "Adjust photo",
    }));

    expect(screen.getByText("original.png")).toBeInTheDocument();

    await user.click(screen.getByRole("button", {
      name: "Cancel crop",
    }));

    expect(screen.getByTestId("avatar"))
      .toHaveTextContent("blob:photo-preview");

    expect(onSave).not.toHaveBeenCalled();
  });
  it("rejects unsupported files", async () => {
    const user = userEvent.setup({ applyAccept: false });
    const onSave = vi.fn();

    render(
      <AccountProfilePhotoPanel
        profile={profile}
        saving={false}
        onSave={onSave}
      />,
    );

    await user.upload(
      screen.getByLabelText("Select profile photo"),
      new File(["invalid"], "photo.svg", {
        type: "image/svg+xml",
      }),
    );

    expect(screen.getByRole("alert"))
      .toHaveTextContent("Choose a JPEG, PNG or WebP image.");

    expect(onSave).not.toHaveBeenCalled();
    expect(createObjectURL).not.toHaveBeenCalled();
  });

  it("requires confirmation before removing a photo", async () => {
    const user = userEvent.setup();
    const onSave = vi.fn().mockResolvedValue(true);

    render(
      <AccountProfilePhotoPanel
        profile={{ ...profile, hasProfilePhoto: true }}
        saving={false}
        onSave={onSave}
      />,
    );

    await user.click(
      screen.getByRole("button", { name: "Remove photo" }),
    );

    expect(onSave).not.toHaveBeenCalled();

    await user.click(
      screen.getByRole("button", { name: "Confirm removal" }),
    );

    expect(onSave).toHaveBeenCalledExactlyOnceWith(null);
  });

  it("allows removal confirmation to be cancelled", async () => {
    const user = userEvent.setup();
    const onSave = vi.fn();

    render(
      <AccountProfilePhotoPanel
        profile={{ ...profile, hasProfilePhoto: true }}
        saving={false}
        onSave={onSave}
      />,
    );

    await user.click(
      screen.getByRole("button", { name: "Remove photo" }),
    );

    await user.click(
      screen.getByRole("button", { name: "Cancel" }),
    );

    expect(onSave).not.toHaveBeenCalled();

    expect(
      screen.queryByRole("button", { name: "Confirm removal" }),
    ).not.toBeInTheDocument();
  });

  it("disables photo changes while saving", () => {
    render(
      <AccountProfilePhotoPanel
        profile={{ ...profile, hasProfilePhoto: true }}
        saving={true}
        onSave={vi.fn()}
      />,
    );

    expect(
      screen.getByRole("button", { name: "Change photo" }),
    ).toBeDisabled();

    expect(
      screen.getByRole("button", { name: "Remove photo" }),
    ).toBeDisabled();
  });
});
