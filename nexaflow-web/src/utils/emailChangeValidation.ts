import { MAX_PASSWORD_LENGTH } from "./passwordValidation";

export const MAX_EMAIL_LENGTH = 254;

interface EmailChangeValidationInput {
  currentEmail: string;
  newEmail: string;
  currentPassword: string;
}

function containsControlCharacters(value: string): boolean {
  return Array.from(value).some((character) => {
    const code = character.charCodeAt(0);

    return code <= 31 || (code >= 127 && code <= 159);
  });
}

export function validateEmailChange({
  currentEmail,
  newEmail,
  currentPassword,
}: EmailChangeValidationInput) {
  const normalizedEmail = newEmail.trim();

  const emailIsValid =
    normalizedEmail.length > 0 &&
    normalizedEmail.length <= MAX_EMAIL_LENGTH &&
    /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(normalizedEmail) &&
    !containsControlCharacters(newEmail);

  const emailIsDifferent =
    normalizedEmail.toLowerCase() !==
    currentEmail.trim().toLowerCase();

  const passwordIsPresent =
    currentPassword.trim().length > 0 &&
    currentPassword.length <= MAX_PASSWORD_LENGTH;

  return {
    normalizedEmail,
    emailIsValid,
    emailIsDifferent,
    passwordIsPresent,
    isValid:
      emailIsValid &&
      emailIsDifferent &&
      passwordIsPresent,
  };
}
