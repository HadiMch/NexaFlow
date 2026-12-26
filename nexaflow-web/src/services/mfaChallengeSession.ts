import type { MfaLoginChallenge } from "./mfaTypes";
import { isMfaLoginChallenge } from "../utils/mfaValidation";

export function createMfaChallengeSession() {
  let current: MfaLoginChallenge | null = null;
  let generation = 0;

  function clear(): void {
    current = null;
    generation += 1;
  }

  function capture(value: unknown): boolean {
    clear();

    if (!isMfaLoginChallenge(value)) {
      return false;
    }

    current = {
      requiresMfa: true,
      challengeToken: value.challengeToken,
      expiresAt: value.expiresAt,
    };

    return true;
  }

  function read(): MfaLoginChallenge | null {
    if (!current) {
      return null;
    }

    if (!isMfaLoginChallenge(current)) {
      clear();
      return null;
    }

    return { ...current };
  }

  function getGeneration(): number {
    return generation;
  }

  function isGenerationCurrent(expected: number): boolean {
    return current !== null && generation === expected;
  }

  function isCurrent(expected: number): boolean {
    return read() !== null && generation === expected;
  }

  return {
    capture,
    read,
    clear,
    getGeneration,
    isCurrent,
    isGenerationCurrent,
  };
}
