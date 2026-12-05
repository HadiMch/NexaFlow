import type {
  RegisterAccountRequest,
} from "../types/accountRegistration";

export const REGISTRATION_LIMITS = {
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
  const value = workspaceName.trim();

  return (
    value.length > 0 &&
    value.length <= REGISTRATION_LIMITS.workspaceName &&
    !controlCharacters.test(workspaceName)
  );
}

export function isValidRegistrationRequest(
  request: RegisterAccountRequest,
): boolean {
  return (
    isValidRegistrationEmail(request.email) &&
    isValidRegistrationPassword(request.password) &&
    request.password === request.confirmPassword &&
    isValidRegistrationWorkspaceName(request.workspaceName)
  );
}
