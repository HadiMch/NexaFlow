import AccountMfaPanel from "../components/account/AccountMfaPanel";
import AccountPasskeysPanel from "../components/account/AccountPasskeysPanel";
import AccountDeactivationPanel from "../components/account/AccountDeactivationPanel";
import AccountSessionsPanel from "../components/account/AccountSessionsPanel";
import AccountSecurityActivityPanel from "../components/account/AccountSecurityActivityPanel";
import {
  CalendarDays,
  Clock,
  RefreshCw,
  ShieldCheck,
  UserRound,
} from "lucide-react";

import Button from "../components/ui/Button";
import AccountProfileForm from "../components/account/AccountProfileForm";
import useAccountProfile from "../hooks/useAccountProfile";
import { useAuth } from "../context/AuthContext";
import useSessionGeneration from "../hooks/useSessionGeneration";
import AccountPasswordForm from "../components/account/AccountPasswordForm";
import AccountEmailChangeForm from "../components/account/AccountEmailChangeForm";
function formatDate(value: string | null): string {
  if (!value) return "Not available";

  const date = new Date(value);

  if (Number.isNaN(date.getTime())) {
    return "Not available";
  }

  return new Intl.DateTimeFormat(undefined, {
    dateStyle: "medium",
    timeStyle: "short",
  }).format(date);
}

function AccountContent() {
  const {
    profile,
    loading,
    saving,
    error,
    success,
    reloadProfile,
    updateProfile,
  } = useAccountProfile();

  const { user } = useAuth();

  const currentProfile = profile?.id === user?.id ? profile : null;

  return (
    <div className="nf-page space-y-6 pb-8">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div className="space-y-2">
          <div className="flex items-center gap-3">
            <UserRound size={28} className="text-indigo-500" />

            <h1 className="nf-text-primary text-2xl font-bold">My Account</h1>
          </div>

          <p className="nf-text-secondary text-sm">
            Manage your personal information and account settings.
          </p>
        </div>

        <Button
          variant="outline"
          icon={<RefreshCw size={16} />}
          disabled={loading || saving}
          onClick={reloadProfile}
        >
          Refresh
        </Button>
      </header>

      {error && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {error}
        </p>
      )}

      {success && (
        <p
          role="status"
          className="text-sm text-emerald-600 dark:text-emerald-400"
        >
          {success}
        </p>
      )}

      {loading ? (
        <section className="nf-surface p-6">
          <p role="status" className="nf-text-muted text-sm">
            Loading your account profile...
          </p>
        </section>
      ) : currentProfile ? (
        <div className="grid items-start gap-6 xl:grid-cols-[2fr_1fr]">
          <div className="space-y-6">
            <AccountProfileForm
              key={JSON.stringify([
                currentProfile.id,
                currentProfile.firstName,
                currentProfile.lastName,
              ])}
              profile={currentProfile}
              saving={saving}
              onSave={updateProfile}
            />
            <AccountEmailChangeForm
              key={currentProfile.email}
              currentEmail={currentProfile.email}
            />
            <AccountPasswordForm />
            <AccountMfaPanel />
            <AccountPasskeysPanel />
            <AccountSessionsPanel />
            <AccountSecurityActivityPanel />
            <AccountDeactivationPanel />
          </div>

          <section className="nf-surface space-y-6 p-5 sm:p-6">
            <header className="flex items-center gap-3">
              <ShieldCheck size={22} className="text-indigo-500" />

              <h2 className="nf-text-primary text-lg font-semibold">
                Account overview
              </h2>
            </header>

            <div className="space-y-1">
              <p className="nf-text-muted text-xs font-medium">
                Email verification
              </p>

              <p
                className={`text-sm font-semibold ${
                  currentProfile.emailConfirmed
                    ? "text-emerald-600 dark:text-emerald-400"
                    : "text-amber-600 dark:text-amber-400"
                }`}
              >
                {currentProfile.emailConfirmed ? "Verified" : "Not verified"}
              </p>
            </div>

            <div className="flex items-start gap-3">
              <CalendarDays size={18} className="nf-text-muted shrink-0" />

              <div className="space-y-1">
                <p className="nf-text-muted text-xs">Member since</p>

                <p className="nf-text-primary text-sm font-medium">
                  {formatDate(currentProfile.createdAt)}
                </p>
              </div>
            </div>

            <div className="flex items-start gap-3">
              <Clock size={18} className="nf-text-muted shrink-0" />

              <div className="space-y-1">
                <p className="nf-text-muted text-xs">Last sign-in</p>

                <p className="nf-text-primary text-sm font-medium">
                  {formatDate(currentProfile.lastLoginAt)}
                </p>
              </div>
            </div>
          </section>
        </div>
      ) : (
        <section className="nf-surface p-6">
          <p className="nf-text-muted text-sm">
            Your account profile is unavailable.
          </p>
        </section>
      )}
    </div>
  );
}

export default function Account() {
  const { user } = useAuth();
  const generation = useSessionGeneration();

  if (!user) return null;

  return (
    <AccountContent
      key={`${user.id}:${generation}`}
    />
  );
}
