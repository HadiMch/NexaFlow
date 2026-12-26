import type { GlobalSearchResult } from "./globalSearch";

const settings = [
  ["profile-photo", "Profile photo", ["avatar", "picture", "image"], "/account"],
  ["personal-profile", "Personal profile", ["display name", "first name", "last name"], "/account"],
  ["email-address", "Email address", ["change email"], "/account"],
  ["password", "Change password", ["credentials", "password"], "/security"],
  ["connected-accounts", "Connected accounts", ["google", "microsoft", "oauth"], "/security"],
  ["mfa", "Two-factor authentication", ["mfa", "2fa", "authenticator", "recovery codes"], "/security"],
  ["passkeys", "Passkeys", ["webauthn", "security key"], "/security"],
  ["sessions", "Account sessions", ["devices", "active sessions"], "/security"],
  ["security-activity", "Security activity", ["security events", "login history"], "/security"],
  ["deactivation", "Account deactivation", ["deactivate account"], "/account"],
] as const;

export const accountSettingsSearchResults: GlobalSearchResult[] =
  settings.map(([id, title, keywords, page]) => ({
    id,
    title,
    description: page === "/security" ? "Account security" : "Account settings",
    category: "Settings",
    path: `${page}?section=${id}`,
    keywords: [...keywords],
  }));
