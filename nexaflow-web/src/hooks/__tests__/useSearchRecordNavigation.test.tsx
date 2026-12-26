import { render, waitFor } from "@testing-library/react";
import { MemoryRouter, useLocation } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";

import useSearchRecordNavigation from "../useSearchRecordNavigation";

const mocks = vi.hoisted(() => ({
  showToast: vi.fn(),
  loadRecord: vi.fn(),
  openRecord: vi.fn(),
  user: {
    id: "account-1",
    sessionId: "session-1",
  },
}));

vi.mock("../../context/AuthContext", () => ({
  useAuth: () => ({ user: mocks.user }),
}));

vi.mock("../useSessionGeneration", () => ({
  default: () => 1,
}));

vi.mock("../../services/workspaceSelection", () => ({
  getWorkspaceId: () => "workspace-1",
}));

vi.mock("../useToast", () => ({
  useToast: () => ({ showToast: mocks.showToast }),
}));

function TestPage({ blocked = false }: { blocked?: boolean }) {
  const location = useLocation();

  useSearchRecordNavigation({
    loadRecord: mocks.loadRecord,
    openRecord: mocks.openRecord,
    blocked,
  });

  return <div data-testid="location">{location.search}</div>;
}

function renderPage(path: string, blocked = false) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <TestPage blocked={blocked} />
    </MemoryRouter>,
  );
}

describe("Search record navigation", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    mocks.loadRecord.mockResolvedValue({ id: 42 });
  });

  it("retrieves and opens the exact record", async () => {
    renderPage("/customers?record=42");

    await waitFor(() => {
      expect(mocks.openRecord).toHaveBeenCalledWith({ id: 42 });
    });

    expect(mocks.loadRecord).toHaveBeenCalledWith(
      42,
      expect.any(AbortSignal),
    );
  });

  it("consumes the record parameter after opening", async () => {
    const view = renderPage("/customers?record=42&filter=all");

    await waitFor(() => {
      expect(view.getByTestId("location").textContent)
        .toBe("?filter=all");
    });

    expect(mocks.openRecord).toHaveBeenCalledTimes(1);
  });

  it.each(["0", "-1", "abc", "1.5", "2147483648"])(
    "rejects invalid record identifier %s",
    async (id) => {
      const view = renderPage(`/customers?record=${id}`);

      await waitFor(() => {
        expect(view.getByTestId("location").textContent).toBe("");
      });

      expect(mocks.loadRecord).not.toHaveBeenCalled();
    },
  );

  it("does not replace an existing active form", () => {
    renderPage("/customers?record=42", true);

    expect(mocks.loadRecord).not.toHaveBeenCalled();
  });

  it("handles unavailable records without opening a form", async () => {
    mocks.loadRecord.mockRejectedValue(new Error("Unavailable"));

    renderPage("/customers?record=42");

    await waitFor(() => {
      expect(mocks.showToast).toHaveBeenCalledWith(
        "This record is no longer available.",
        "error",
      );
    });

    expect(mocks.openRecord).not.toHaveBeenCalled();
  });

  it("cancels pending retrieval when the page unmounts", async () => {
    let resolveRecord!: (record: { id: number }) => void;

    mocks.loadRecord.mockReturnValue(
      new Promise((resolve) => {
        resolveRecord = resolve;
      }),
    );

    const view = renderPage("/customers?record=42");

    await waitFor(() => {
      expect(mocks.loadRecord).toHaveBeenCalled();
    });

    const signal = mocks.loadRecord.mock.calls[0][1] as AbortSignal;

    view.unmount();

    expect(signal.aborted).toBe(true);

    resolveRecord({ id: 42 });
    await Promise.resolve();

    expect(mocks.openRecord).not.toHaveBeenCalled();
  });
});
