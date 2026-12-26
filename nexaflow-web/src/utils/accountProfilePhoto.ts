import axios from "axios";

export const MAX_PROFILE_PHOTO_BYTES = 5 * 1024 * 1024;

export const PROFILE_PHOTO_ACCEPT =
  "image/jpeg,image/png,image/webp";

const allowedTypes = new Set([
  "image/jpeg",
  "image/png",
  "image/webp",
]);

export function validateProfilePhoto(file: File): string | null {
  if (!allowedTypes.has(file.type)) {
    return "Choose a JPEG, PNG or WebP image.";
  }

  if (file.size === 0) {
    return "The selected image is empty.";
  }

  if (file.size > MAX_PROFILE_PHOTO_BYTES) {
    return "Choose an image no larger than 5 MB.";
  }

  return null;
}

export function getProfilePhotoError(error: unknown): string {
  if (axios.isAxiosError(error)) {
    switch (error.response?.status) {
      case 400:
        return "The photo could not be accepted. Check its format, dimensions and size.";
      case 401:
        return "Your session has expired. Sign in again.";
      case 409:
        return "Your profile changed. Refresh the page and try again.";
      case 413:
        return "The selected image is too large.";
      case 429:
        return "Too many requests. Please try again later.";
    }
  }

  return "Unable to update your profile photo. Please try again.";
}

export function getProfileInitials(
  displayName?: string | null,
  firstName?: string | null,
  lastName?: string | null,
  email?: string,
): string {
  const name =
    displayName?.trim() ||
    [firstName, lastName].filter(Boolean).join(" ").trim() ||
    email?.split("@")[0] ||
    "U";

  return name
    .split(/\s+/)
    .slice(0, 2)
    .map((part) => Array.from(part)[0] ?? "")
    .join("")
    .toUpperCase();
}
