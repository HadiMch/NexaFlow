import "../styles/security-premium.css";
import { useCallback, useEffect, useState } from "react";
import { useSearchParams } from "react-router";
import { ShieldCheck } from "lucide-react";

import { useAuth } from "../context/AuthContext";
import useSessionGeneration from "../hooks/useSessionGeneration";

import AccountPasswordCard from "../components/account/AccountPasswordCard";
import AccountConnectedAccountsPanel from "../components/account/AccountConnectedAccountsPanel";
import AccountMfaPanel from "../components/account/AccountMfaPanel";
import AccountPasskeysPanel from "../components/account/AccountPasskeysPanel";
import AccountSessionsPanel from "../components/account/AccountSessionsPanel";
import AccountSecurityActivityPanel from "../components/account/AccountSecurityActivityPanel";

import SecurityOverview from "../components/account/SecurityOverview";
import { initialSecurityOverview } from "../types/securityOverview";

function SecurityContent() {
  const [overview, setOverview] = useState(initialSecurityOverview);

  const reportMfa = useCallback((mfaEnabled: boolean | null) => {
    setOverview((current) => ({ ...current, mfaEnabled }));
  }, []);

  const reportPasskeys = useCallback((passkeyCount: number | null) => {
    setOverview((current) => ({ ...current, passkeyCount }));
  }, []);

  const reportConnected = useCallback((connectedAccountCount: number | null) => {
    setOverview((current) => ({ ...current, connectedAccountCount }));
  }, []);

  const reportSessions = useCallback((sessionCount: number | null) => {
    setOverview((current) => ({ ...current, sessionCount }));
  }, []);
  const [searchParams] = useSearchParams();
  const requestedSection = searchParams.get("section");

  useEffect(() => {
    if (!requestedSection) return;

    document
      .getElementById(`account-section-${requestedSection}`)
      ?.scrollIntoView({
        block: "start",
        behavior: "auto",
      });
  }, [requestedSection]);

  return (
    <div className="nf-page nf-security-premium space-y-6">
      <header className="space-y-2">
        <div className="flex items-center gap-3">
          <ShieldCheck size={28} className="text-indigo-500" />

          <h1 className="nf-text-primary text-2xl font-bold">
            Security
          </h1>
        </div>

        <p className="nf-text-secondary text-sm">
          Manage your authentication methods, sessions and account security.
        </p>
      </header>

      <SecurityOverview overview={overview} />

      <div className="nf-security-grid">
            <div
              id="account-section-password"
              className={requestedSection === "password"
                ? "nf-search-target nf-account-search-section"
                : "nf-account-search-section"}
            >
              <AccountPasswordCard />
            </div>
            <div
              id="account-section-connected-accounts"
              className={requestedSection === "connected-accounts"
                ? "nf-search-target nf-account-search-section"
                : "nf-account-search-section"}
            >
              <AccountConnectedAccountsPanel onCountChange={reportConnected} />
            </div>
            <div
              id="account-section-mfa"
              className={requestedSection === "mfa"
                ? "nf-search-target nf-account-search-section"
                : "nf-account-search-section"}
            >
              <AccountMfaPanel onStatusChange={reportMfa} />
            </div>
            <div
              id="account-section-passkeys"
              className={requestedSection === "passkeys"
                ? "nf-search-target nf-account-search-section"
                : "nf-account-search-section"}
            >
              <AccountPasskeysPanel onCountChange={reportPasskeys} />
            </div>
            <div
              id="account-section-sessions"
              className={requestedSection === "sessions"
                ? "nf-search-target nf-account-search-section"
                : "nf-account-search-section"}
            >
              <AccountSessionsPanel onCountChange={reportSessions} />
            </div>
            <div
              id="account-section-security-activity"
              className={requestedSection === "security-activity"
                ? "nf-search-target nf-account-search-section"
                : "nf-account-search-section"}
            >
              <AccountSecurityActivityPanel />
            </div>
      </div>
    </div>
  );
}

export default function Security() {
  const { user } = useAuth();
  const generation = useSessionGeneration();

  if (!user) return null;

  return (
    <SecurityContent key={`${user.id}:${generation}`} />
  );
}
