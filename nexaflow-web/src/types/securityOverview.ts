export interface SecurityOverviewState {
  mfaEnabled: boolean | null;
  passkeyCount: number | null;
  connectedAccountCount: number | null;
  sessionCount: number | null;
}

export const initialSecurityOverview: SecurityOverviewState = {
  mfaEnabled: null,
  passkeyCount: null,
  connectedAccountCount: null,
  sessionCount: null,
};
