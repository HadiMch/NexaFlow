import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import useRegistrationOperation from "../useRegistrationOperation";

import {
  resetSessionExpiration,
} from "../../services/apiSecurity/sessionEvents";

import {
  clearAccountSession,
  selectAccountSession,
} from "../../services/apiSecurity/accountSessionSelection";

const response = { message: "Accepted" };

function setup() {
  const execute = vi.fn<
    (request: string, signal: AbortSignal) => Promise<typeof response>
  >().mockResolvedValue(response);

  const hook = renderHook(() =>
    useRegistrationOperation("register", execute),
  );

  return { ...hook, execute };
}

describe("registration operation lifecycle", () => {
  beforeEach(() => {
    clearAccountSession();
    resetSessionExpiration();
  });

  it("completes a successful operation", async () => {
    const { result, execute } = setup();

    await act(async () => {
      expect(await result.current.submit("request")).toBe(true);
    });

    expect(execute).toHaveBeenCalledOnce();
    expect(result.current.completed).toBe(true);
    expect(result.current.submitting).toBe(false);
    expect(result.current.error).toBe("");
  });

  it("blocks simultaneous duplicate submissions", async () => {
    const { result, execute } = setup();

    await act(async () => {
      await Promise.all([
        result.current.submit("first"),
        result.current.submit("second"),
        result.current.submit("third"),
      ]);
    });

    expect(execute).toHaveBeenCalledOnce();
  });

  it("blocks repeated submissions before React rerenders", async () => {
    const { result, execute } = setup();

    await act(async () => {
      const submit = result.current.submit;

      expect(await submit("first")).toBe(true);
      expect(await submit("second")).toBe(false);
    });

    expect(execute).toHaveBeenCalledOnce();
  });

  it("allows another submission after an explicit reset", async () => {
    const { result, execute } = setup();

    await act(async () => {
      await result.current.submit("first");
    });

    act(() => result.current.reset());

    await act(async () => {
      await result.current.submit("second");
    });

    expect(execute).toHaveBeenCalledTimes(2);
  });

  it("does not expose raw server errors", async () => {
    const { result, execute } = setup();

    execute.mockRejectedValue(new Error("private-server-details"));

    await act(async () => {
      expect(await result.current.submit("request")).toBe(false);
    });

    expect(result.current.completed).toBe(false);
    expect(result.current.submitting).toBe(false);
    expect(result.current.error).not.toBe("");
    expect(result.current.error).not.toContain("private-server-details");
  });

  it("allows an explicit retry after failure", async () => {
    const { result, execute } = setup();

    execute.mockRejectedValueOnce(new Error("Failed"));

    await act(async () => {
      expect(await result.current.submit("request")).toBe(false);
      expect(await result.current.submit("request")).toBe(true);
    });

    expect(execute).toHaveBeenCalledTimes(2);
    expect(result.current.completed).toBe(true);
  });

  it("aborts an outstanding request on unmount", async () => {
    const { result, execute, unmount } = setup();

    let release!: (value: typeof response) => void;

    execute.mockImplementation(() =>
      new Promise((resolve) => { release = resolve; }),
    );

    let pending!: Promise<boolean>;

    act(() => {
      pending = result.current.submit("request");
    });

    const signal = execute.mock.calls[0][1];

    unmount();

    expect(signal.aborted).toBe(true);

    release(response);

    expect(await pending).toBe(false);
  });

  it("ignores outdated completion after reset", async () => {
    const { result, execute } = setup();

    let release!: (value: typeof response) => void;

    execute.mockImplementationOnce(() =>
      new Promise((resolve) => { release = resolve; }),
    );

    let pending!: Promise<boolean>;

    act(() => {
      pending = result.current.submit("old");
    });

    act(() => result.current.reset());

    await act(async () => {
      release(response);
      expect(await pending).toBe(false);
    });

    expect(result.current.completed).toBe(false);
  });

  it("ignores completion after authentication generation changes", async () => {
    const { result, execute } = setup();

    let release!: (value: typeof response) => void;

    execute.mockImplementation(() =>
      new Promise((resolve) => { release = resolve; }),
    );

    let pending!: Promise<boolean>;

    act(() => {
      pending = result.current.submit("request");
    });

    resetSessionExpiration();

    await act(async () => {
      release(response);
      expect(await pending).toBe(false);
    });

    expect(result.current.completed).toBe(false);
  });

  it("ignores completion after the selected account changes", async () => {
    const { result, execute } = setup();

    let release!: (value: typeof response) => void;

    execute.mockImplementation(() =>
      new Promise((resolve) => { release = resolve; }),
    );

    let pending!: Promise<boolean>;

    act(() => {
      pending = result.current.submit("request");
    });

    selectAccountSession("1234567890abcdef1234567890abcdef");

    await act(async () => {
      release(response);
      expect(await pending).toBe(false);
    });

    expect(result.current.completed).toBe(false);

    clearAccountSession();
  });
});
