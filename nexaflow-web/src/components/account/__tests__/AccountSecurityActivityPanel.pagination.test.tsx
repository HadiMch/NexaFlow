import { localCalendarDate } from "../../../utils/securityActivityDate";
import {
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from "vitest";

import {
  render,
  screen,
  waitFor,
} from "@testing-library/react";

import userEvent from "@testing-library/user-event";

import AccountSecurityActivityPanel from "../AccountSecurityActivityPanel";

import {
  accountSecurityActivityService,
} from "../../../services/accountSecurityActivityService";

import {
  resetSessionExpiration,
} from "../../../services/apiSecurity/sessionEvents";

import {
  createActivityPage,
  successfulSignIn,
  failedSignIn,
} from "./securityActivityTestUtils";

vi.mock("../../../services/accountSecurityActivityService", () => ({
  accountSecurityActivityService: {
    list: vi.fn(),
  },
}));

describe("Security activity pagination", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    resetSessionExpiration();
  });

  it("navigates to the next page", async () => {
    vi.mocked(accountSecurityActivityService.list)
      .mockResolvedValueOnce(
        createActivityPage([successfulSignIn], 1, true),
      )
      .mockResolvedValueOnce(
        createActivityPage([failedSignIn], 2),
      );

    render(<AccountSecurityActivityPanel />);

    const user = userEvent.setup();

    await screen.findByText("Successful sign-in");

    await user.click(screen.getByRole("button", {
      name: "View all activity",
    }));

    expect(screen.getByRole("dialog", {
      name: "Security activity history",
    })).toBeInTheDocument();

    await user.click(screen.getByRole("button", {
      name: "Next",
    }));

    expect(await screen.findByText("Unsuccessful sign-in"))
      .toBeInTheDocument();

    expect(screen.queryByText("Successful sign-in"))
      .not.toBeInTheDocument();

    expect(screen.getByText("Page 2")).toBeInTheDocument();

    expect(accountSecurityActivityService.list)
      .toHaveBeenLastCalledWith(2, 20, expect.anything(), localCalendarDate());
  });

  it("returns to the previous page", async () => {
    vi.mocked(accountSecurityActivityService.list)
      .mockImplementation(async (page = 1) =>
        page === 1
          ? createActivityPage([successfulSignIn], 1, true)
          : createActivityPage([failedSignIn], 2),
      );

    render(<AccountSecurityActivityPanel />);

    const user = userEvent.setup();

    await screen.findByText("Successful sign-in");

    await user.click(screen.getByRole("button", {
      name: "View all activity",
    }));

    expect(screen.getByRole("dialog", {
      name: "Security activity history",
    })).toBeInTheDocument();

    await user.click(screen.getByRole("button", {
      name: "Next",
    }));

    await screen.findByText("Unsuccessful sign-in");

    await user.click(screen.getByRole("button", {
      name: "Previous",
    }));

    expect(await screen.findByText("Successful sign-in"))
      .toBeInTheDocument();
  });

  it("refreshes from the first page", async () => {
    vi.mocked(accountSecurityActivityService.list)
      .mockResolvedValueOnce(
        createActivityPage([successfulSignIn], 1, true),
      )
      .mockResolvedValueOnce(
        createActivityPage([failedSignIn], 2),
      )
      .mockResolvedValueOnce(
        createActivityPage([successfulSignIn]),
      );

    render(<AccountSecurityActivityPanel />);

    const user = userEvent.setup();

    await screen.findByText("Successful sign-in");

    await user.click(screen.getByRole("button", {
      name: "View all activity",
    }));

    expect(screen.getByRole("dialog", {
      name: "Security activity history",
    })).toBeInTheDocument();

    await user.click(screen.getByRole("button", {
      name: "Next",
    }));

    await screen.findByText("Unsuccessful sign-in");

    await user.click(screen.getByRole("button", {
      name: "Refresh activity",
    }));

    await waitFor(() => {
      expect(accountSecurityActivityService.list)
        .toHaveBeenLastCalledWith(1, 20, expect.anything(), localCalendarDate());
    });

    expect(await screen.findByText("Successful sign-in"))
      .toBeInTheDocument();
  });

  it("disables navigation beyond available history", async () => {
    vi.mocked(accountSecurityActivityService.list)
      .mockResolvedValueOnce(
        createActivityPage([successfulSignIn], 1, true),
      )
      .mockResolvedValueOnce(
        createActivityPage([failedSignIn], 2),
      );

    render(<AccountSecurityActivityPanel />);

    const user = userEvent.setup();

    await screen.findByText("Successful sign-in");

    await user.click(screen.getByRole("button", {
      name: "View all activity",
    }));

    expect(screen.getByRole("dialog", {
      name: "Security activity history",
    })).toBeInTheDocument();

    expect(screen.getByRole("button", {
      name: "Previous",
    })).toBeDisabled();

    await user.click(screen.getByRole("button", {
      name: "Next",
    }));

    await screen.findByText("Unsuccessful sign-in");

    expect(screen.getByRole("button", {
      name: "Next",
    })).toBeDisabled();
  });

  it("selects a previous date and resets pagination", async () => {
    vi.mocked(accountSecurityActivityService.list)
      .mockResolvedValue(createActivityPage([successfulSignIn], 1, true));

    render(<AccountSecurityActivityPanel />);

    const user = userEvent.setup();

    await screen.findByText("Successful sign-in");

    await user.click(screen.getByRole("button", {
      name: "View all activity",
    }));

    await user.click(screen.getByRole("button", {
      name: "Next",
    }));

    await screen.findByText("Page 2");

    const previousDate = new Date();
    previousDate.setDate(previousDate.getDate() - 1);

    await user.click(screen.getByRole("button", {
      name: "Previous date",
    }));

    await waitFor(() => {
      expect(accountSecurityActivityService.list)
        .toHaveBeenLastCalledWith(
          1,
          20,
          expect.anything(),
          localCalendarDate(previousDate),
        );
    });

    expect(screen.getByLabelText("Activity date"))
      .toHaveValue(localCalendarDate(previousDate));

    expect(screen.getByText("Page 1")).toBeInTheDocument();

    await user.click(screen.getByRole("button", {
      name: "Today",
    }));

    await waitFor(() => {
      expect(accountSecurityActivityService.list)
        .toHaveBeenLastCalledWith(
          1,
          20,
          expect.anything(),
          localCalendarDate(),
        );
    });
  });
});
