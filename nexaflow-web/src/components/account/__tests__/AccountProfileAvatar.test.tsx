import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from "vitest";

import {
  act,
  cleanup,
  render,
  screen,
  waitFor,
} from "@testing-library/react";

import AccountProfileAvatar from "../AccountProfileAvatar";
import { accountProfilePhotoService } from "../../../services/accountProfilePhotoService";

vi.mock("../../../services/accountProfilePhotoService", () => ({
  accountProfilePhotoService: {
    get: vi.fn(),
  },
}));

describe("AccountProfileAvatar", () => {
  const createObjectURL = vi.fn(() => "blob:stored-photo");
  const revokeObjectURL = vi.fn();

  beforeEach(() => {
    vi.resetAllMocks();

    createObjectURL.mockReturnValue("blob:stored-photo");

    vi.stubGlobal("URL", class extends URL {
      static createObjectURL = createObjectURL;
      static revokeObjectURL = revokeObjectURL;
    });
  });

  afterEach(() => {
    cleanup();
    vi.unstubAllGlobals();
  });

  it("does not request a photo when none exists", () => {
    render(
      <AccountProfileAvatar
        hasPhoto={false}
        initials="TU"
      />,
    );

    expect(screen.getByText("TU")).toBeInTheDocument();
    expect(accountProfilePhotoService.get).not.toHaveBeenCalled();
  });

  it("retrieves the authenticated account photo", async () => {
    vi.mocked(accountProfilePhotoService.get).mockResolvedValue(
      new Blob(["photo"], { type: "image/jpeg" }),
    );

    render(
      <AccountProfileAvatar
        hasPhoto={true}
        initials="TU"
        size="small"
      />,
    );

    const image = await screen.findByRole("img", {
      name: "Your profile photo",
    });

    expect(image).toHaveAttribute("src", "blob:stored-photo");
    expect(accountProfilePhotoService.get).toHaveBeenCalledTimes(1);
  });

  it("falls back to initials when retrieval fails", async () => {
    vi.mocked(accountProfilePhotoService.get).mockRejectedValue(
      new Error("Photo unavailable"),
    );

    render(
      <AccountProfileAvatar
        hasPhoto={true}
        initials="TU"
      />,
    );

    await waitFor(() => {
      expect(accountProfilePhotoService.get).toHaveBeenCalled();
    });

    expect(screen.getByText("TU")).toBeInTheDocument();
    expect(screen.queryByRole("img")).not.toBeInTheDocument();
  });

  it("releases the stored object URL when unmounted", async () => {
    vi.mocked(accountProfilePhotoService.get).mockResolvedValue(
      new Blob(["photo"], { type: "image/jpeg" }),
    );

    const { unmount } = render(
      <AccountProfileAvatar
        hasPhoto={true}
        initials="TU"
      />,
    );

    await screen.findByRole("img");

    unmount();

    expect(revokeObjectURL)
      .toHaveBeenCalledWith("blob:stored-photo");
  });

  it("does not display a late photo from a previous account", async () => {
    let resolvePhoto!: (blob: Blob) => void;

    const pending = new Promise<Blob>((resolve) => {
      resolvePhoto = resolve;
    });

    vi.mocked(accountProfilePhotoService.get)
      .mockReturnValueOnce(pending);

    const { rerender } = render(
      <AccountProfileAvatar
        key="account-a"
        hasPhoto={true}
        initials="AA"
      />,
    );

    const signal = vi.mocked(accountProfilePhotoService.get)
      .mock.calls[0][0];

    rerender(
      <AccountProfileAvatar
        key="account-b"
        hasPhoto={false}
        initials="BB"
      />,
    );

    expect(signal?.aborted).toBe(true);

    await act(async () => {
      resolvePhoto(new Blob(["old photo"], {
        type: "image/jpeg",
      }));

      await pending;
    });

    expect(screen.getByText("BB")).toBeInTheDocument();
    expect(screen.queryByRole("img")).not.toBeInTheDocument();
    expect(createObjectURL).not.toHaveBeenCalled();
  });
});
