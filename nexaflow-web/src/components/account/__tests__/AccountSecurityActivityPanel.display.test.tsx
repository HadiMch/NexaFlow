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
} from "@testing-library/react";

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

describe("Security activity display", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    resetSessionExpiration();
  });

  it("displays recorded security events", async () => {
    vi.mocked(accountSecurityActivityService.list)
      .mockResolvedValue(
        createActivityPage([successfulSignIn, failedSignIn]),
      );

    render(<AccountSecurityActivityPanel />);

    expect(await screen.findByText("Successful sign-in"))
      .toBeInTheDocument();

    expect(screen.getByText("Unsuccessful sign-in"))
      .toBeInTheDocument();

    expect(screen.getByText("Microsoft Edge · Windows"))
      .toBeInTheDocument();
  });

  it("displays a loading state", () => {
    vi.mocked(accountSecurityActivityService.list)
      .mockImplementation(() => new Promise(() => {}));

    render(<AccountSecurityActivityPanel />);

    expect(screen.getByText("Loading security activity..."))
      .toBeInTheDocument();
  });

  it("displays an empty history", async () => {
    vi.mocked(accountSecurityActivityService.list)
      .mockResolvedValue(createActivityPage());

    render(<AccountSecurityActivityPanel />);

    expect(await screen.findByText("No security activity recorded for this date."))
      .toBeInTheDocument();
  });

  it("displays a safe error without backend details", async () => {
    vi.mocked(accountSecurityActivityService.list)
      .mockRejectedValue(new Error("Sensitive database information"));

    render(<AccountSecurityActivityPanel />);

    expect(await screen.findByRole("alert"))
      .toHaveTextContent("Unable to load your security activity.");

    expect(screen.queryByText("Sensitive database information"))
      .not.toBeInTheDocument();
  });

  it("does not display raw user agent content", async () => {
    vi.mocked(accountSecurityActivityService.list)
      .mockResolvedValue(createActivityPage([
        {
          ...successfulSignIn,
          userAgent: "<script>unsafe content</script>",
        },
      ]));

    render(<AccountSecurityActivityPanel />);

    expect(await screen.findByText("Successful sign-in"))
      .toBeInTheDocument();

    expect(screen.queryByText(/unsafe content/))
      .not.toBeInTheDocument();
  });

  it("displays the number of revoked sessions", async () => {
    vi.mocked(accountSecurityActivityService.list)
      .mockResolvedValue(createActivityPage([
        {
          ...successfulSignIn,
          type: "OtherSessionsRevoked",
          affectedSessionCount: 3,
        },
      ]));

    render(<AccountSecurityActivityPanel />);

    expect(await screen.findByText("Sessions revoked: 3"))
      .toBeInTheDocument();
  });
});
