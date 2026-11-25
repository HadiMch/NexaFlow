import type { ChangePasswordRequest } from "../types/account";

export const MIN_PASSWORD_LENGTH = 14;
export const MAX_PASSWORD_LENGTH = 256;
export const MIN_UNIQUE_CHARACTERS = 4;

export function validatePasswordChange({
  currentPassword,
  newPassword,
  confirmNewPassword,
}: ChangePasswordRequest) {
  const meetsLengthRequirement =
    newPassword.length >= MIN_PASSWORD_LENGTH &&
    newPassword.length <= MAX_PASSWORD_LENGTH;

  const meetsUniqueCharacterRequirement =
    new Set(newPassword.split("")).size >= MIN_UNIQUE_CHARACTERS;

  const passwordsMatch = newPassword === confirmNewPassword;

  const passwordIsDifferent = currentPassword !== newPassword;

  const isValid =
    currentPassword.length > 0 &&
    currentPassword.length <= MAX_PASSWORD_LENGTH &&
    meetsLengthRequirement &&
    meetsUniqueCharacterRequirement &&
    passwordsMatch &&
    passwordIsDifferent;

  return {
    meetsLengthRequirement,
    meetsUniqueCharacterRequirement,
    passwordsMatch,
    passwordIsDifferent,
    isValid,
  };
}
