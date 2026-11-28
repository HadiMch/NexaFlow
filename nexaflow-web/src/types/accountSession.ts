export interface AccountSession {
  id: string;
  createdAt: string;
  expiresAt: string;
  lastSeenAt: string;
  userAgent: string | null;
  isCurrent: boolean;
}
