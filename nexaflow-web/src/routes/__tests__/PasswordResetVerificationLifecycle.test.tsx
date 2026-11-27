import { act, fireEvent, render, screen } from "@testing-library/react";
import { BrowserRouter, useNavigate } from "react-router";
import { afterEach, beforeEach, describe, expect, it } from "vitest";

import PasswordResetVerificationLifecycle from "../PasswordResetVerificationLifecycle";

import {
  capturePasswordResetVerification,
  clearPasswordResetVerification,
  getPasswordResetVerification,
} from "../../services/passwordResetVerificationSession";

const PATH = "/account/reset-password";
const REQUEST_ID = "27e40bd7-36d1-48b7-9fb4-808bc85d2c01";
const TOKEN = "SyntheticRecoveryToken";

function NavigationControls() {
  const navigate = useNavigate();

  return (
    <>
      <button onClick={() => navigate("/login")}>
        Login
      </button>

      <button onClick={() => navigate("/account")}>
        Account
      </button>

      <button onClick={() => navigate("/forgot-password")}>
        Forgot password
      </button>

      <button onClick={() => navigate(PATH)}>
        Recovery
      </button>
    </>
  );
}

function renderLifecycle() {
  return render(
    <BrowserRouter>
      <PasswordResetVerificationLifecycle />
      <NavigationControls />
    </BrowserRouter>,
  );
}

describe("Password reset verification lifecycle", () => {
  beforeEach(() => {
    clearPasswordResetVerification();

    window.history.replaceState(
      null,
      "",
      `${PATH}#requestId=${REQUEST_ID}&token=${TOKEN}`,
    );

    capturePasswordResetVerification();
  });

  afterEach(() => {
    clearPasswordResetVerification();
    window.history.replaceState(null, "", "/");
  });

  it("retains captured credentials on the recovery page", () => {
    renderLifecycle();

    expect(getPasswordResetVerification()?.token).toBe(TOKEN);
    expect(window.location.hash).toBe("");
  });

  it.each(["Login", "Account", "Forgot password"])(
    "clears credentials when navigating to %s",
    (destination) => {
      renderLifecycle();

      fireEvent.click(
        screen.getByRole("button", { name: destination }),
      );

      expect(getPasswordResetVerification()).toBeNull();
    },
  );

  it("does not restore discarded credentials on return", () => {
    renderLifecycle();

    fireEvent.click(screen.getByRole("button", { name: "Login" }));
    fireEvent.click(screen.getByRole("button", { name: "Recovery" }));

    expect(getPasswordResetVerification()).toBeNull();
  });

  it("clears credentials when the document is unloaded", () => {
    renderLifecycle();

    act(() => {
      window.dispatchEvent(new Event("pagehide"));
    });

    expect(getPasswordResetVerification()).toBeNull();
  });
});
