export function getAccountNameError(
  value: string,
  label: string,
  required = true,
): string {
  const trimmed = value.trim();

  if (!trimmed && required) {
    return `${label} is required.`;
  }

  if (trimmed.length > 100) {
    return `${label} must not exceed 100 characters.`;
  }

  if (Array.from(trimmed).some((character) => {
    const code = character.charCodeAt(0);
    return code <= 31 || (code >= 127 && code <= 159);
  })) {
    return `${label} contains unsupported characters.`;
  }

  return "";
}
