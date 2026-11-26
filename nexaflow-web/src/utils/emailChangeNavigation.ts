import {
  EMAIL_CHANGE_VERIFICATION_PATH,
} from "./emailChangeVerification";

export function isEmailChangeVerificationNavigation(
  pathname: string,
  state: unknown,
): boolean {
  if (pathname === EMAIL_CHANGE_VERIFICATION_PATH) {
    return true;
  }

  if (
    pathname !== "/login" ||
    typeof state !== "object" ||
    state === null ||
    !("from" in state)
  ) {
    return false;
  }

  return state.from === EMAIL_CHANGE_VERIFICATION_PATH;
}
