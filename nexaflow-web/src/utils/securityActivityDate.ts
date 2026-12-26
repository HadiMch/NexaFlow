export function localCalendarDate(value = new Date()): string {
  const year = value.getFullYear();
  const month = String(value.getMonth() + 1).padStart(2, "0");
  const day = String(value.getDate()).padStart(2, "0");

  return `${year}-${month}-${day}`;
}

export function securityActivityDateRange(date: string) {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(date)) {
    throw new Error("Invalid calendar date.");
  }

  const start = new Date(`${date}T00:00:00`);

  if (
    Number.isNaN(start.getTime()) ||
    localCalendarDate(start) !== date
  ) {
    throw new Error("Invalid calendar date.");
  }

  const end = new Date(start);
  end.setDate(end.getDate() + 1);

  return {
    fromUtc: start.toISOString(),
    toUtc: end.toISOString(),
  };
}

export function shiftCalendarDate(
  date: string,
  amount: number,
): string {
  const value = new Date(`${date}T12:00:00`);
  value.setDate(value.getDate() + amount);

  return localCalendarDate(value);
}
