import { validateProfilePhoto } from "./accountProfilePhoto";

import type {
  RegisterAccountRequest,
} from "../types/accountRegistration";

const REGISTRATION_LIMITS = {
  email: 254,
  passwordMinimum: 14,
  passwordMaximum: 128,
  passwordDistinctCharacters: 4,
  workspaceName: 120,
  token: 4096,
} as const;

const controlCharacters = /[\p{Cc}]/u;

export function isValidRegistrationEmail(email: string): boolean {
  const value = email.trim();

  return (
    value.length > 0 &&
    value.length <= REGISTRATION_LIMITS.email &&
    !controlCharacters.test(value) &&
    /^[^\s@]+@[^\s@]+$/u.test(value)
  );
}

export function isValidRegistrationPassword(
  password: string,
): boolean {
  return (
    password.length >= REGISTRATION_LIMITS.passwordMinimum &&
    password.length <= REGISTRATION_LIMITS.passwordMaximum &&
    new Set(password.split("")).size >=
      REGISTRATION_LIMITS.passwordDistinctCharacters &&
    password.trim().length > 0 &&
    !controlCharacters.test(password)
  );
}

export function isValidRegistrationWorkspaceName(
  workspaceName: string,
): boolean {
  return (
    workspaceName.length <= REGISTRATION_LIMITS.workspaceName &&
    !controlCharacters.test(workspaceName)
  );
}

export function isValidRegistrationDisplayName(
  displayName: string,
): boolean {
  return (
    displayName.trim().length > 0 &&
    displayName.length <= 100 &&
    !controlCharacters.test(displayName)
  );
}

export function isValidRegistrationRequest(
  request: RegisterAccountRequest,
): boolean {
  return (
    isValidRegistrationEmail(request.email) &&
    isValidRegistrationDisplayName(request.displayName ?? "") &&
    isValidRegistrationPassword(request.password) &&
    request.password === request.confirmPassword &&
    isValidRegistrationWorkspaceName(request.workspaceName) &&
    (!request.profilePhoto ||
      validateProfilePhoto(request.profilePhoto) === null)
  );
}
