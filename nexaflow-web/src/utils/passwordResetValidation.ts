import {
  MIN_PASSWORD_LENGTH,
  MAX_PASSWORD_LENGTH,
  MIN_UNIQUE_CHARACTERS,
} from "./passwordValidation";

import type {
  PasswordResetCredentials,
} from "../types/passwordRecovery";

export function validatePasswordReset({
  newPassword,
  confirmNewPassword,
}: PasswordResetCredentials) {
  const meetsLengthRequirement =
    newPassword.length >= MIN_PASSWORD_LENGTH &&
    newPassword.length <= MAX_PASSWORD_LENGTH;

  const meetsUniqueCharacterRequirement =
    new Set(newPassword.split("")).size >= MIN_UNIQUE_CHARACTERS;

  const passwordsMatch = newPassword === confirmNewPassword;

  const isValid =
    meetsLengthRequirement &&
    meetsUniqueCharacterRequirement &&
    passwordsMatch;

  return {
    meetsLengthRequirement,
    meetsUniqueCharacterRequirement,
    passwordsMatch,
    isValid,
  };
}
