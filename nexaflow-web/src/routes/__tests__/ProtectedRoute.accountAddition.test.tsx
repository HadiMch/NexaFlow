import { cleanup, render, waitFor } from "@testing-library/react";
import { MemoryRouter, Routes, Route } from "react-router";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import ProtectedRoute from "../ProtectedRoute";

import {
  beginAccountAddition,
  clearAccountAddition,
  markAccountAdditionLoginReached,
} from "../../services/accountAdditionSession";

const mocks = vi.hoisted(() => ({
  cancelAddAccount: vi.fn(),
}));

vi.mock("../../context/AuthContext", () => ({
  useAuth: () => ({
    status: "anonymous",
    user: null,
    mfaPending: false,
    cancelAddAccount: mocks.cancelAddAccount,
  }),
}));

vi.mock("../../hooks/useSessionGeneration", () => ({
  default: () => 0,
}));

const SESSION = "11111111111111111111111111111111";

function renderRoute() {
  return render(
    <MemoryRouter initialEntries={["/"]}>
      <Routes>
        <Route path="/login" element={<div>Login page</div>} />
        <Route element={<ProtectedRoute />}>
          <Route index element={<div>Dashboard</div>} />
        </Route>
      </Routes>
    </MemoryRouter>,
  );
}

describe("ProtectedRoute account addition restoration", () => {
  beforeEach(() => {
    clearAccountAddition();
    vi.resetAllMocks();
  });

  afterEach(() => {
    cleanup();
    clearAccountAddition();
  });

  it("does not restore before reaching the login page", () => {
    beginAccountAddition(SESSION);

    const view = renderRoute();

    expect(view.getByText("Login page")).toBeTruthy();
    expect(mocks.cancelAddAccount).not.toHaveBeenCalled();
  });

  it("restores the previous account when returning from login", async () => {
    beginAccountAddition(SESSION);
    markAccountAdditionLoginReached();

    mocks.cancelAddAccount.mockResolvedValue(undefined);

    renderRoute();

    await waitFor(() => {
      expect(mocks.cancelAddAccount).toHaveBeenCalledTimes(1);
    });
  });

  it("does not restore without an active account-addition operation", () => {
    const view = renderRoute();

    expect(view.getByText("Login page")).toBeTruthy();
    expect(mocks.cancelAddAccount).not.toHaveBeenCalled();
  });
});
