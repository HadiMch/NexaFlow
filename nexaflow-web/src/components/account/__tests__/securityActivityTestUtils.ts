import type {
  AccountSecurityEvent,
  AccountSecurityEventPage,
} from "../../../types/accountSecurityActivity";

export const successfulSignIn: AccountSecurityEvent = {
  id: "11111111-1111-4111-8111-111111111111",
  type: "SignInSucceeded",
  occurredAt: "2026-11-28T10:00:00Z",
  userAgent: "Windows Chrome/120 Edg/120",
  affectedSessionCount: null,
};

export const failedSignIn: AccountSecurityEvent = {
  id: "22222222-2222-4222-8222-222222222222",
  type: "SignInFailed",
  occurredAt: "2026-11-28T09:00:00Z",
  userAgent: null,
  affectedSessionCount: null,
};

export function createActivityPage(
  items: AccountSecurityEvent[] = [],
  page = 1,
  hasMore = false,
): AccountSecurityEventPage {
  return {
    items,
    page,
    pageSize: 20,
    hasMore,
  };
}
