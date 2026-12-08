import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from "vitest";

import { createMfaChallengeSession } from "./mfaChallengeSession";

describe("MFA challenge session", () => {
  const challenge = {
    requiresMfa: true as const,
    challengeToken: "A".repeat(43),
    expiresAt: "2026-12-07T12:05:00Z",
  };

  beforeEach(() => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date("2026-12-07T12:00:00Z"));
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("starts empty", () => {
    expect(createMfaChallengeSession().read()).toBeNull();
  });

  it("captures a valid challenge", () => {
    const session = createMfaChallengeSession();

    expect(session.capture(challenge)).toBe(true);
    expect(session.read()).toEqual(challenge);
  });

  it("clears an existing challenge on invalid replacement", () => {
    const session = createMfaChallengeSession();

    session.capture(challenge);

    expect(session.capture({})).toBe(false);
    expect(session.read()).toBeNull();
  });

  it("expires a challenge automatically when accessed", () => {
    const session = createMfaChallengeSession();

    session.capture(challenge);

    vi.advanceTimersByTime(300_000);

    expect(session.read()).toBeNull();
  });

  it("invalidates a superseded generation", () => {
    const session = createMfaChallengeSession();

    session.capture(challenge);

    const generation = session.getGeneration();

    session.capture({
      ...challenge,
      challengeToken: "B".repeat(43),
    });

    expect(session.isCurrent(generation)).toBe(false);
  });

  it("invalidates a cleared generation", () => {
    const session = createMfaChallengeSession();

    session.capture(challenge);

    const generation = session.getGeneration();

    session.clear();

    expect(session.isCurrent(generation)).toBe(false);
    expect(session.read()).toBeNull();
  });

  it("keeps independent instances isolated", () => {
    const first = createMfaChallengeSession();
    const second = createMfaChallengeSession();

    first.capture(challenge);

    expect(second.read()).toBeNull();
  });

  it("does not expose a mutable internal reference", () => {
    const session = createMfaChallengeSession();

    session.capture(challenge);

    const result = session.read()!;

    result.challengeToken = "B".repeat(43);

    expect(session.read()?.challengeToken)
      .toBe(challenge.challengeToken);
  });

  it("rejects a generation after expiration", () => {
    const session = createMfaChallengeSession();

    session.capture(challenge);

    const generation = session.getGeneration();

    vi.advanceTimersByTime(300_000);

    expect(session.isCurrent(generation)).toBe(false);
  });
});

describe("MFA in-flight verification generation", () => {
  it("preserves an in-flight generation until explicitly cleared", () => {
    vi.useFakeTimers();

    try {
      vi.setSystemTime(
        new Date("2026-12-07T12:00:00Z"),
      );

      const session = createMfaChallengeSession();

      expect(session.capture({
        requiresMfa: true,
        challengeToken: "A".repeat(43),
        expiresAt: "2026-12-07T12:05:00Z",
      })).toBe(true);

      const generation = session.getGeneration();

      vi.advanceTimersByTime(300_000);

      expect(session.isGenerationCurrent(generation))
        .toBe(true);

      session.clear();

      expect(session.isGenerationCurrent(generation))
        .toBe(false);
    } finally {
      vi.useRealTimers();
    }
  });

  it("rejects the generation of a replaced challenge", () => {
    const session = createMfaChallengeSession();

    const expiresAt = new Date(
      Date.now() + 300_000,
    ).toISOString();

    session.capture({
      requiresMfa: true,
      challengeToken: "A".repeat(43),
      expiresAt,
    });

    const generation = session.getGeneration();

    session.capture({
      requiresMfa: true,
      challengeToken: "B".repeat(43),
      expiresAt,
    });

    expect(session.isGenerationCurrent(generation))
      .toBe(false);
  });
});
