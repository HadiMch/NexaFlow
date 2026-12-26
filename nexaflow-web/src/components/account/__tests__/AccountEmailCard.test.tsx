import { afterEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import AccountEmailCard from "../AccountEmailCard";

describe("AccountEmailCard", () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("displays a verified email address", () => {
    render(
      <AccountEmailCard
        email="account@example.com"
        emailConfirmed
      />,
    );

    expect(screen.getByText("account@example.com")).toBeInTheDocument();
    expect(screen.getByText("Verified email")).toBeInTheDocument();
  });

  it("displays an unverified email address", () => {
    render(
      <AccountEmailCard
        email="account@example.com"
        emailConfirmed={false}
      />,
    );

    expect(screen.getByText("Unverified email")).toBeInTheDocument();
  });

  it("copies the current account email", async () => {
    const user = userEvent.setup();

    const writeText = vi.spyOn(navigator.clipboard, "writeText")
      .mockResolvedValue(undefined);

    render(
      <AccountEmailCard
        email="account@example.com"
        emailConfirmed
      />,
    );

    await user.click(screen.getByRole("button", {
      name: "Copy email",
    }));

    expect(writeText).toHaveBeenCalledExactlyOnceWith("account@example.com");
    expect(await screen.findByText("Copied")).toBeInTheDocument();
  });

  it("reports clipboard failures without claiming success", async () => {
    const user = userEvent.setup();

    vi.spyOn(navigator.clipboard, "writeText")
      .mockRejectedValue(new Error("Clipboard unavailable"));

    render(
      <AccountEmailCard
        email="account@example.com"
        emailConfirmed
      />,
    );

    await user.click(screen.getByRole("button", {
      name: "Copy email",
    }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Unable to copy the email address",
    );

    expect(screen.queryByText("Copied")).not.toBeInTheDocument();
  });
});
