import { afterEach, beforeEach, describe, expect, it } from "vitest";

import {
  captureOwnershipTransferScope,
  isOwnershipTransferScopeCurrent,
} from "../ownershipTransferSessionScope";

import {
  clearAccountSession,
  selectAccountSession,
} from "../../services/apiSecurity/accountSessionSelection";

import {
  invalidateSessionGeneration,
  resetSessionExpiration,
} from "../../services/apiSecurity/sessionEvents";

const first = "11111111111111111111111111111111";
const second = "22222222222222222222222222222222";

describe("ownership transfer session scope", () => {
  beforeEach(() => {
    clearAccountSession();
    resetSessionExpiration();
    selectAccountSession(first);
  });

  afterEach(() => {
    clearAccountSession();
    resetSessionExpiration();
  });

  it("recognizes the current authentication scope", () => {
    const scope = captureOwnershipTransferScope();

    expect(isOwnershipTransferScopeCurrent(scope)).toBe(true);
  });

  it("rejects a different account session", () => {
    const scope = captureOwnershipTransferScope();

    selectAccountSession(second);

    expect(isOwnershipTransferScopeCurrent(scope)).toBe(false);
  });

  it("rejects a cleared account session", () => {
    const scope = captureOwnershipTransferScope();

    clearAccountSession();

    expect(isOwnershipTransferScopeCurrent(scope)).toBe(false);
  });

  it("rejects an invalidated authentication generation", () => {
    const scope = captureOwnershipTransferScope();

    invalidateSessionGeneration();

    expect(isOwnershipTransferScopeCurrent(scope)).toBe(false);
  });

  it("rejects switching away and back to the same account", () => {
    const scope = captureOwnershipTransferScope();

    selectAccountSession(second);
    selectAccountSession(first);

    expect(isOwnershipTransferScopeCurrent(scope)).toBe(false);
  });

  it("preserves the scope when selecting the same session", () => {
    const scope = captureOwnershipTransferScope();

    selectAccountSession(first);

    expect(isOwnershipTransferScopeCurrent(scope)).toBe(true);
  });
});
