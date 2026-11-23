export function isValidWorkspaceName(name: string): boolean {
  const length = name.trim().length;

  return length >= 1 && length <= 120;
}
