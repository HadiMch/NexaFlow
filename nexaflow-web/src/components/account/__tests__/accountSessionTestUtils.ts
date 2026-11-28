import type { AccountSession } from "../../../types/accountSession";

export const currentSession: AccountSession = {
  id: "11111111-1111-4111-8111-111111111111",
  createdAt: "2026-11-28T10:00:00Z",
  lastSeenAt: "2026-11-28T12:00:00Z",
  expiresAt: "2026-11-28T18:00:00Z",
  userAgent: "Windows Chrome/120 Edg/120",
  isCurrent: true,
};

export const otherSession: AccountSession = {
  id: "22222222-2222-4222-8222-222222222222",
  createdAt: "2026-11-28T09:00:00Z",
  lastSeenAt: "2026-11-28T11:00:00Z",
  expiresAt: "2026-11-28T17:00:00Z",
  userAgent: "Android Chrome/120 Mobile",
  isCurrent: false,
};
