import { act, renderHook } from "@testing-library/react";
import { vi } from "vitest";

import usePasswordResetConfirmation from "../usePasswordResetConfirmation";

export const verification = {
  requestId: "27e40bd7-36d1-48b7-9fb4-808bc85d2c01",
  token: "SyntheticVerificationToken",
};

export const password = "SecureRecoveryPassword!2026";

export const successfulResponse = {
  message: "Password reset successfully.",
  requiresReauthentication: true,
};

export function setupConfirmation() {
  const onCompleted = vi.fn();

  const hook = renderHook(() =>
    usePasswordResetConfirmation(verification, onCompleted),
  );

  act(() => {
    hook.result.current.setNewPassword(password);
    hook.result.current.setConfirmNewPassword(password);
  });

  return {
    ...hook,
    onCompleted,
  };
}
