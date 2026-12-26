export function getAccountInitials(
  firstName?: string | null,
  lastName?: string | null,
  displayName?: string | null,
  email?: string | null,
): string {
  const first = firstName?.trim() ?? "";
  const last = lastName?.trim() ?? "";

  const initial = (value: string) =>
    Array.from(value)[0] ?? "";

  if (first && last) {
    return (initial(first) + initial(last)).toLocaleUpperCase();
  }

  const name = displayName?.trim() || first || last;

  if (name) {
    const parts = name.split(/\s+/).filter(Boolean);

    if (parts.length > 1) {
      return (
        initial(parts[0]) +
        initial(parts[parts.length - 1])
      ).toLocaleUpperCase();
    }

    return Array.from(name)
      .slice(0, 2)
      .join("")
      .toLocaleUpperCase();
  }

  const localPart = email?.trim().split("@")[0] ?? "";

  return (
    Array.from(localPart).slice(0, 2).join("") || "?"
  ).toLocaleUpperCase();
}
