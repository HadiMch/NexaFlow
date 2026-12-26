import AccountSecurityShortcut from "../components/account/AccountSecurityShortcut";
import "../styles/account-premium.css";
import useUnsavedChangesWarning from "../hooks/useUnsavedChangesWarning";
import { useEffect, useState } from "react";
import { Navigate, useSearchParams } from "react-router";

import AccountDangerZone from "../components/account/AccountDangerZone";
import {
  CalendarDays,
  Clock,
  RefreshCw,
  ShieldCheck,
  UserRound,
} from "lucide-react";

import Button from "../components/ui/Button";
import AccountProfileForm from "../components/account/AccountProfileForm";
import AccountProfilePhotoPanel from "../components/account/AccountProfilePhotoPanel";
import useAccountProfile from "../hooks/useAccountProfile";
import { useAuth } from "../context/AuthContext";
import useSessionGeneration from "../hooks/useSessionGeneration";
import AccountEmailCard from "../components/account/AccountEmailCard";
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
  const [profileDirty, setProfileDirty] = useState(false);
  const [photoDirty, setPhotoDirty] = useState(false);

  const hasUnsavedChanges = profileDirty || photoDirty;

  useUnsavedChangesWarning(hasUnsavedChanges);
  const {
    profile,
    loading,
    saving,
    error,
    success,
    reloadProfile,
    updateProfile,
    updateProfilePhoto,
  } = useAccountProfile();

  const { user, refreshSession } = useAuth();

  const currentProfile = profile?.id === user?.id ? profile : null;

  const [searchParams] = useSearchParams();
  const requestedSection = searchParams.get("section");
  const profileAvailable = Boolean(currentProfile);

  useEffect(() => {
    if (loading || !profileAvailable || !requestedSection) return;

    document
      .getElementById(`account-section-${requestedSection}`)
      ?.scrollIntoView({
        block: "start",
        behavior: "auto",
      });
  }, [loading, profileAvailable, requestedSection]);


  function handleRefresh() {
    if (loading || saving) return;

    if (
      hasUnsavedChanges &&
      !window.confirm("Discard your unsaved changes and refresh your account?")
    ) {
      return;
    }

    reloadProfile();
  }

  async function handleProfilePhotoSave(
    file: File | null,
  ): Promise<boolean> {
    const saved = await updateProfilePhoto(file);

    if (saved && typeof refreshSession === "function") {
      try {
        await refreshSession({ preserveView: true });
      } catch {
        // A refresh failure must not undo a successful photo write.
      }
    }

    return saved;
  }

  async function handleProfileSave(
    request: Parameters<typeof updateProfile>[0],
  ): Promise<boolean> {
    const saved = await updateProfile(request);

    if (saved && typeof refreshSession === "function") {
      try {
        await refreshSession({ preserveView: true });
      } catch {
        // The profile write succeeded; refresh failure must not undo it.
      }
    }

    return saved;
  }

  return (
    <div className="nf-page nf-account-premium space-y-6">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div className="space-y-2">
          <div className="flex items-center gap-3">
            <span className="nf-account-heading-icon">
              <UserRound size={26} aria-hidden="true" />
            </span>

            <h1 className="nf-text-primary text-2xl font-bold">My Account</h1>
          </div>

          <p className="nf-text-secondary text-sm">
            Manage your identity, personal information and account preferences.
          </p>
        </div>

        <Button
          variant="outline"
          icon={<RefreshCw size={16} className={loading ? "animate-spin" : undefined} aria-hidden="true" />}
          disabled={loading || saving}
          onClick={handleRefresh}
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
        <div className="flex min-w-0 flex-col gap-6">
          <div className="nf-account-grid">
            <div
              id="account-section-profile-photo"
              className={requestedSection === "profile-photo"
                ? "nf-search-target nf-account-search-section"
                : "nf-account-search-section"}
            >
              <AccountProfilePhotoPanel
              key={currentProfile.id}
              profile={currentProfile}
              saving={saving}
              onSave={handleProfilePhotoSave}
              onDirtyChange={setPhotoDirty}
            >
          <section className="nf-account-overview space-y-4 border-t border-slate-500/20 pt-5">
            <header className="flex items-center gap-3">
              <ShieldCheck size={22} className="text-indigo-500" />

              <h2 className="nf-text-primary text-lg font-semibold">
                Account overview
              </h2>
            </header>
            <div className="nf-account-metrics">

            <div className="nf-account-metric min-w-0 space-y-1">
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

            <div className="nf-account-metric flex items-start gap-3">
              <CalendarDays size={18} className="nf-text-muted shrink-0" />

              <div className="min-w-0 space-y-1">
                <p className="nf-text-muted text-xs">Member since</p>

                <p className="nf-text-primary text-sm font-medium">
                  {formatDate(currentProfile.createdAt)}
                </p>
              </div>
            </div>

            <div className="nf-account-metric flex items-start gap-3">
              <Clock size={18} className="nf-text-muted shrink-0" />

              <div className="min-w-0 space-y-1">
                <p className="nf-text-muted text-xs">Last sign-in</p>

                <p className="nf-text-primary text-sm font-medium">
                  {formatDate(currentProfile.lastLoginAt)}
                </p>
              </div>
            </div>
            </div>
          </section>
              </AccountProfilePhotoPanel>
            </div>
            <div
              id="account-section-personal-profile"
              className={requestedSection === "personal-profile"
                ? "nf-search-target nf-account-search-section"
                : "nf-account-search-section"}
            >
              <AccountProfileForm
              key={JSON.stringify([
                currentProfile.id,
                currentProfile.displayName,
                currentProfile.firstName,
                currentProfile.lastName,
              ])}
              profile={currentProfile}
              saving={saving}
              onSave={handleProfileSave}
              onDirtyChange={setProfileDirty}>
<div className="nf-account-email-integrated">
<div
              id="account-section-email-address"
              className={requestedSection === "email-address"
                ? "nf-search-target nf-account-search-section"
                : "nf-account-search-section"}
            >
              <AccountEmailCard integrated
                key={currentProfile.email}
                email={currentProfile.email}
                emailConfirmed={currentProfile.emailConfirmed}
              />
</div>
</div>
</AccountProfileForm>
</div>
            <div id="account-section-security-shortcut">
              <AccountSecurityShortcut />
            </div>
            <div
              id="account-section-deactivation"
              className={requestedSection === "deactivation"
                ? "nf-search-target nf-account-search-section"
                : "nf-account-search-section"}
            >
              <AccountDangerZone />
            </div>
          </div>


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

  const [searchParams] = useSearchParams();
  const section = searchParams.get("section");

  if (!user) return null;

  const securitySections = [
    "password",
    "connected-accounts",
    "mfa",
    "passkeys",
    "sessions",
    "security-activity",
  ];

  if (section && securitySections.includes(section)) {
    return (
      <Navigate
        to={`/security?${searchParams.toString()}`}
        replace
      />
    );
  }

  return (
    <AccountContent
      key={`${user.id}:${generation}`}
    />
  );
}
