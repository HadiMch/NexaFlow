import { ArrowUpRight, ShieldCheck } from "lucide-react";
import { Link } from "react-router";

export default function AccountSecurityShortcut() {
  return (
    <section className="nf-surface nf-account-security-shortcut space-y-5 p-5 sm:p-6">
      <header className="flex items-center gap-3">
        <span className="nf-account-security-icon">
          <ShieldCheck size={24} aria-hidden="true" />
        </span>

        <div className="min-w-0">
          <h2 className="nf-text-primary text-lg font-semibold">
            Account security
          </h2>
          <p className="nf-text-muted text-sm">
            Stay in control of your account.
          </p>
        </div>
      </header>

      <p className="nf-text-secondary text-sm leading-relaxed">
        Manage your password, authentication methods,
        connected accounts and active sessions.
      </p>

      <Link
        to="/security"
        className="nf-account-security-link nf-focusable"
      >
        <span>Security settings</span>
        <ArrowUpRight size={18} aria-hidden="true" />
      </Link>
    </section>
  );
}
