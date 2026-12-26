import { act, fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import ExternalAuthenticationButtons from "../ExternalAuthenticationButtons";
import { externalAuthenticationService } from "../../../services/externalAuthenticationService";

vi.mock("../../../services/externalAuthenticationService", () => ({
  externalAuthenticationService: {
    getProviders: vi.fn(),
    start: vi.fn(),
  },
}));

const getProviders = vi.mocked(
  externalAuthenticationService.getProviders,
);

const start = vi.mocked(
  externalAuthenticationService.start,
);

describe("ExternalAuthenticationButtons", () => {
  beforeEach(() => {
    vi.clearAllMocks();

    getProviders.mockResolvedValue({
      google: true,
      microsoft: true,
    });
  });

  it("renders enabled Google and Microsoft providers", async () => {
    render(
      <ExternalAuthenticationButtons
        rememberMe={false}
        returnPath="/dashboard"
        disabled={false}
      />,
    );

    const googleButton = await screen.findByRole("button", {
      name: "Continue with Google",
    });

    const microsoftButton = screen.getByRole("button", {
      name: "Continue with Microsoft",
    });

    expect(googleButton).toBeInTheDocument();
    expect(microsoftButton).toBeInTheDocument();

    expect(googleButton).not.toHaveTextContent("Continue with Google");
    expect(microsoftButton).not.toHaveTextContent("Continue with Microsoft");
  });

  it("starts Google login with the selected session preferences", async () => {
    render(
      <ExternalAuthenticationButtons
        rememberMe={true}
        returnPath="/dashboard"
        disabled={false}
      />,
    );

    fireEvent.click(
      await screen.findByRole("button", {
        name: /continue with google/i,
      }),
    );

    expect(start).toHaveBeenCalledWith(
      "google",
      true,
      "/dashboard",
    );
  });

  it("resets provider loading states when browser Back restores the login page", async () => {
    render(
      <ExternalAuthenticationButtons
        rememberMe={false}
        returnPath="/dashboard"
        disabled={false}
      />,
    );

    fireEvent.click(
      await screen.findByRole("button", {
        name: "Continue with Google",
      }),
    );

    expect(
      screen.getByRole("button", { name: "Connecting to Google" }),
    ).toHaveAttribute("aria-busy", "true");

    act(() => {
      window.dispatchEvent(new Event("pageshow"));
    });

    const google = screen.getByRole("button", {
      name: "Continue with Google",
    });

    const microsoft = screen.getByRole("button", {
      name: "Continue with Microsoft",
    });

    expect(google).toBeEnabled();
    expect(microsoft).toBeEnabled();
    expect(google).toHaveAttribute("aria-busy", "false");
    expect(microsoft).toHaveAttribute("aria-busy", "false");
    expect(start).toHaveBeenCalledOnce();
  });
  it("hides disabled providers", async () => {
    getProviders.mockResolvedValue({
      google: true,
      microsoft: false,
    });

    render(
      <ExternalAuthenticationButtons
        rememberMe={false}
        returnPath="/dashboard"
        disabled={false}
      />,
    );

    expect(
      await screen.findByRole("button", {
        name: /continue with google/i,
      }),
    ).toBeInTheDocument();

    expect(
      screen.queryByRole("button", {
        name: /continue with microsoft/i,
      }),
    ).not.toBeInTheDocument();
  });

  it("disables provider buttons while authentication is busy", async () => {
    render(
      <ExternalAuthenticationButtons
        rememberMe={false}
        returnPath="/dashboard"
        disabled={true}
      />,
    );

    expect(
      await screen.findByRole("button", {
        name: /continue with google/i,
      }),
    ).toBeDisabled();

    expect(
      screen.getByRole("button", {
        name: /continue with microsoft/i,
      }),
    ).toBeDisabled();
  });
});
