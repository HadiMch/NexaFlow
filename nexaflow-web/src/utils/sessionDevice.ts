export interface SessionDevice {
  browser: string;
  platform: string;
  mobile: boolean;
}

export function describeSessionDevice(
  userAgent: string | null,
): SessionDevice {
  const agent = userAgent ?? "";

  let browser = "Unknown browser";
  let platform = "Unknown platform";

  if (/Edg(?:A|iOS)?\//i.test(agent)) {
    browser = "Microsoft Edge";
  } else if (/OPR\/|Opera/i.test(agent)) {
    browser = "Opera";
  } else if (/Firefox\/|FxiOS\//i.test(agent)) {
    browser = "Firefox";
  } else if (/Chrome\/|CriOS\//i.test(agent)) {
    browser = "Chrome";
  } else if (/Safari\//i.test(agent)) {
    browser = "Safari";
  }

  if (/Android/i.test(agent)) {
    platform = "Android";
  } else if (/iPhone|iPad|iPod/i.test(agent)) {
    platform = "iOS";
  } else if (/Windows/i.test(agent)) {
    platform = "Windows";
  } else if (/Macintosh|Mac OS X/i.test(agent)) {
    platform = "macOS";
  } else if (/Linux/i.test(agent)) {
    platform = "Linux";
  }

  return {
    browser,
    platform,
    mobile: /Android|iPhone|iPad|iPod|Mobile/i.test(agent),
  };
}

export function formatSessionDate(value: string): string {
  const date = new Date(value);

  if (Number.isNaN(date.getTime())) {
    return "Unavailable";
  }

  return date.toLocaleString(undefined, {
    dateStyle: "medium",
    timeStyle: "short",
  });
}
