import { describe, expect, it } from "vitest";

import type { AuthStatus } from "../../context/AuthContext";

import {
  shouldClearVerificationOnAuthTransition,
} from "../emailChangeAuthTransition";

type Transition = [
  string | null,
  AuthStatus,
  string | null,
  boolean,
];

const transitions: Transition[] = [
  [null, "loading", null, false],
  [null, "anonymous", null, false],
  [null, "authenticated", "user-a", false],
  [null, "error", null, false],
  ["user-a", "authenticated", "user-a", false],
  ["user-a", "authenticated", "user-b", true],
  ["user-a", "anonymous", null, true],
  ["user-a", "loading", null, false],
  ["user-a", "error", null, false],
  ["user-a", "authenticated", null, true],
];

describe("shouldClearVerificationOnAuthTransition", () => {
  it.each(transitions)(
    "evaluates transition %s -> %s -> %s",
    (previous, status, current, expected) => {
      expect(
        shouldClearVerificationOnAuthTransition(
          previous,
          status,
          current,
        ),
      ).toBe(expected);
    },
  );
});
