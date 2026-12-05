import { StrictMode } from "react";
import { describe, expect, it, beforeEach, afterEach } from "vitest";
import { act, fireEvent, render, screen } from "@testing-library/react";
import { Link, MemoryRouter, Route, Routes } from "react-router";

import RegistrationVerificationLifecycle from "../RegistrationVerificationLifecycle";

import {
  clearRegistrationVerification,
  getRegistrationVerification,
} from "../../services/accountRegistrationVerificationSession";

const path = "/account/verify-registration";

const verification = {
  requestId: "12345678-1234-1234-1234-123456789abc",
  token: "A".repeat(43),
};

function createVerificationUrl() {
  const encoded = btoa(verification.token)
    .replace(/\+/g, "-")
    .replace(/\//g, "_")
    .replace(/=+$/, "");

  return `${path}#requestId=${verification.requestId}&token=${encoded}`;
}

function TestRoutes() {
  return (
    <>
      <RegistrationVerificationLifecycle />

      <Routes>
        <Route
          path={path}
          element={
            <div>
              <h1>Verification page</h1>
              <Link to="/register">Leave verification</Link>
            </div>
          }
        />

        <Route
          path="/register"
          element={
            <div>
              <h1>Registration page</h1>
              <Link to={path}>Return to verification</Link>
            </div>
          }
        />
      </Routes>
    </>
  );
}

function renderLifecycle() {
  return render(
    <StrictMode>
      <MemoryRouter initialEntries={[path]}>
        <TestRoutes />
      </MemoryRouter>
    </StrictMode>,
  );
}

describe("RegistrationVerificationLifecycle", () => {
  beforeEach(() => {
    clearRegistrationVerification();
    window.history.replaceState(null, "", createVerificationUrl());
  });

  afterEach(() => {
    clearRegistrationVerification();
    window.history.replaceState(null, "", "/");
  });

  it("preserves captured credentials during React Strict Mode initialization", () => {
    renderLifecycle();

    expect(getRegistrationVerification()).toEqual(verification);
    expect(window.location.hash).toBe("");
    expect(window.location.search).toBe("");
  });

  it("clears credentials when navigating away from verification", async () => {
    renderLifecycle();

    expect(getRegistrationVerification()).toEqual(verification);

    fireEvent.click(screen.getByRole("link", {
      name: "Leave verification",
    }));

    expect(
      await screen.findByRole("heading", {
        name: "Registration page",
      }),
    ).toBeInTheDocument();

    expect(getRegistrationVerification()).toBeNull();
  });

  it("does not restore consumed credentials when returning without a new link", async () => {
    renderLifecycle();

    fireEvent.click(screen.getByRole("link", {
      name: "Leave verification",
    }));

    await screen.findByRole("heading", {
      name: "Registration page",
    });

    fireEvent.click(screen.getByRole("link", {
      name: "Return to verification",
    }));

    await screen.findByRole("heading", {
      name: "Verification page",
    });

    expect(getRegistrationVerification()).toBeNull();
  });

  it("clears credentials when the browser page is hidden", () => {
    renderLifecycle();

    expect(getRegistrationVerification()).toEqual(verification);

    act(() => {
      window.dispatchEvent(new Event("pagehide"));
    });

    expect(getRegistrationVerification()).toBeNull();
  });

  it("rejects query-string credentials and sanitizes the URL", () => {
    window.history.replaceState(
      null,
      "",
      `${path}?requestId=${verification.requestId}&token=${verification.token}`,
    );

    renderLifecycle();

    expect(getRegistrationVerification()).toBeNull();
    expect(window.location.search).toBe("");
    expect(window.location.hash).toBe("");
  });
});
