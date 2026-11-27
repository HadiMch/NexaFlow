import { fireEvent, render, screen } from "@testing-library/react";
import { BrowserRouter, useNavigate } from "react-router";
import { afterEach, beforeEach, describe, expect, it } from "vitest";

import PasswordResetVerificationLifecycle from "../PasswordResetVerificationLifecycle";

import {
  capturePasswordResetVerification,
  clearPasswordResetVerification,
  getPasswordResetVerification,
} from "../../services/passwordResetVerificationSession";

const PATH = "/account/reset-password";

const FIRST_ID = "27e40bd7-36d1-48b7-9fb4-808bc85d2c01";
const SECOND_ID = "37e40bd7-36d1-48b7-9fb4-808bc85d2c01";

function NavigationControls() {
  const navigate = useNavigate();

  return (
    <>
      <button
        onClick={() =>
          navigate(`${PATH}#requestId=${SECOND_ID}&token=SecondToken`)
        }
      >
        Replace verification
      </button>

      <button onClick={() => navigate(`${PATH}#invalid`)}>
        Invalid verification
      </button>

      <button onClick={() => navigate(`${PATH}?token=UnsafeToken`)}>
        Unsafe query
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

describe("Password reset verification replacement", () => {
  beforeEach(() => {
    clearPasswordResetVerification();

    window.history.replaceState(
      null,
      "",
      `${PATH}#requestId=${FIRST_ID}&token=FirstToken`,
    );

    capturePasswordResetVerification();
  });

  afterEach(() => {
    clearPasswordResetVerification();
    window.history.replaceState(null, "", "/");
  });

  it("replaces an earlier verification with new credentials", () => {
    renderLifecycle();

    fireEvent.click(
      screen.getByRole("button", { name: "Replace verification" }),
    );

    expect(getPasswordResetVerification()).toEqual({
      requestId: SECOND_ID,
      token: "SecondToken",
    });

    expect(window.location.hash).toBe("");
  });

  it.each(["Invalid verification", "Unsafe query"])(
    "discards earlier credentials after %s",
    (destination) => {
      renderLifecycle();

      fireEvent.click(
        screen.getByRole("button", { name: destination }),
      );

      expect(getPasswordResetVerification()).toBeNull();
      expect(window.location.hash).toBe("");
      expect(window.location.search).toBe("");
    },
  );
});
