export interface AccountSecurityEvent {
  id: string;
  type: string;
  occurredAt: string;
  userAgent: string | null;
  affectedSessionCount: number | null;
}

export interface AccountSecurityEventPage {
  items: AccountSecurityEvent[];
  page: number;
  pageSize: number;
  hasMore: boolean;
}
