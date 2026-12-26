import {
  ShieldCheck,
  Fingerprint,
  Link2,
  Monitor,
  Smartphone,
} from "lucide-react";

import type { SecurityOverviewState } from "../../types/securityOverview";

interface Props {
  overview: SecurityOverviewState;
}

export default function SecurityOverview({ overview }: Props) {
  const metrics = [
    {
      label: "Two-factor authentication",
      value: overview.mfaEnabled === null
        ? "Unavailable"
        : overview.mfaEnabled ? "Enabled" : "Not enabled",
      icon: Smartphone,
      target: "mfa",
    },
    {
      label: "Registered passkeys",
      value: overview.passkeyCount ?? "Unavailable",
      icon: Fingerprint,
      target: "passkeys",
    },
    {
      label: "Connected accounts",
      value: overview.connectedAccountCount ?? "Unavailable",
      icon: Link2,
      target: "connected-accounts",
    },
    {
      label: "Active sessions",
      value: overview.sessionCount ?? "Unavailable",
      icon: Monitor,
      target: "sessions",
    },
  ];

  return (
    <section
      className="nf-security-hero"
      aria-label="Security overview"
    >
      <div className="flex items-start gap-4">
        <div className="nf-security-hero-icon">
          <ShieldCheck size={32} aria-hidden="true" />
        </div>

        <div className="min-w-0 space-y-2">
          <p className="text-xs font-semibold uppercase tracking-widest">
            Account protection
          </p>

          <h2 className="text-2xl font-bold">
            Your security overview
          </h2>

          <p className="nf-text-secondary text-sm">
            Review your sign-in methods, authentication protection
            and active sessions in one place.
          </p>
        </div>
      </div>

      <div className="nf-security-metrics">
        {metrics.map(({ label, value, icon: Icon, target }) => (
          <button
            key={target}
            type="button"
            className="nf-security-metric nf-focusable"
            onClick={() => {
              document
                .getElementById(`account-section-${target}`)
                ?.scrollIntoView({ block: "start" });
            }}
          >
            <Icon size={20} aria-hidden="true" />
            <span className="nf-text-muted text-xs">{label}</span>
            <strong className={
              target === "mfa" && overview.mfaEnabled === false
                ? "nf-security-mfa-attention text-lg"
                : "nf-text-primary text-lg"
            }>
              {value}
            </strong>
          </button>
        ))}
      </div>
    </section>
  );
}
