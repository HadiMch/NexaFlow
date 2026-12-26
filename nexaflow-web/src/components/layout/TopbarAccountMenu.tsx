import TopbarAccountSwitchPanel from "./TopbarAccountSwitchPanel";
import { useEffect, useId, useRef, useState } from "react";
import { Link, useNavigate } from "react-router";

import {
  ChevronDown,
  LoaderCircle,
  LogOut,
  UserRound,
  UsersRound,
  UserRoundPlus,
  ShieldCheck,
} from "lucide-react";

import { useAuth } from "../../context/AuthContext";
import useSessionGeneration from "../../hooks/useSessionGeneration";
import { getProfileInitials } from "../../utils/accountProfilePhoto";
import AccountProfileAvatar from "../account/AccountProfileAvatar";
import ProfilePhotoPreviewDialog from "../account/ProfilePhotoPreviewDialog";
import "../../styles/auth-layout.css";

export default function TopbarAccountMenu() {
  const { user, logout, restoreRememberedSession, beginAddAccount } = useAuth();
  const navigate = useNavigate();
  const generation = useSessionGeneration();

  const [open, setOpen] = useState(false);
  const [switchPanelOpen, setSwitchPanelOpen] = useState(false);
  const [previewUrl, setPreviewUrl] = useState<string | null>(null);
  const [loggingOut, setLoggingOut] = useState(false);
  const [error, setError] = useState("");

  const rootRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const panelId = useId();

  const displayName = user?.displayName?.trim() || "Account";

  const avatarKey = `${user?.id ?? "anonymous"}:${user?.sessionId ?? "none"}:${generation}:${user?.profilePhotoUpdatedAt ?? "none"}`;

  const initials = getProfileInitials(
    user?.displayName,
    null,
    null,
    user?.email,
  );

  useEffect(() => {
    if (!open || previewUrl) return;

    function handlePointer(event: PointerEvent) {
      if (
        event.target instanceof Node &&
        !rootRef.current?.contains(event.target)
      ) {
        setOpen(false);
      }
    }

    function handleKey(event: KeyboardEvent) {
      if (event.key === "Escape") {
        setOpen(false);
        triggerRef.current?.focus();
      }
    }

    document.addEventListener("pointerdown", handlePointer);
    document.addEventListener("keydown", handleKey);

    return () => {
      document.removeEventListener("pointerdown", handlePointer);
      document.removeEventListener("keydown", handleKey);
    };
  }, [open, previewUrl]);

  function handleAddAccount() {
    if (loggingOut || !beginAddAccount) return;

    setError("");

    try {
      beginAddAccount();
      setOpen(false);
      navigate("/login", { state: { addingAccount: true } });
    } catch {
      setError("Unable to add another account. Please try again.");
    }
  }

  async function handleLogout() {
    if (loggingOut) return;

    setLoggingOut(true);
    setError("");

    try {
      await logout();
      setOpen(false);
    } catch {
      setError("Unable to sign out. Please try again.");
    } finally {
      setLoggingOut(false);
    }
  }

  return (
    <div
      ref={rootRef}
      className="nf-topbar-account"
      onBlur={(event) => {
        if (
          !previewUrl && event.relatedTarget instanceof Node &&
          !event.currentTarget.contains(event.relatedTarget)
        ) {
          setOpen(false);
        }
      }}
    >
      <button
        ref={triggerRef}
        type="button"
        className="nf-topbar-account-trigger nf-focusable"
        aria-label={`Account options for ${displayName}`}
        aria-expanded={open}
        aria-controls={panelId}
        onClick={() => {
          setSwitchPanelOpen(false);
          setOpen((current) => !current);
        }}
      >
        <span className="nf-topbar-account-identity">
          <span className="nf-topbar-avatar">
            <AccountProfileAvatar
              key={avatarKey}
              hasPhoto={user?.hasProfilePhoto === true}
              initials={initials}
              size="small"
            />
          </span>

          <span
            className="nf-topbar-display-name"
            title={displayName}
          >
            {displayName}
          </span>
        </span>

        <ChevronDown
          size={14}
          aria-hidden="true"
          className={
            open
              ? "nf-topbar-account-chevron is-open"
              : "nf-topbar-account-chevron"
          }
        />
      </button>

      {open && (
        <div
          id={panelId}
          className="nf-topbar-dropdown"
          aria-label="Account options"
        >
          {switchPanelOpen ? (
            <TopbarAccountSwitchPanel
              onBack={() => setSwitchPanelOpen(false)}
              onComplete={() => {
                setSwitchPanelOpen(false);
                setOpen(false);
              }}
            />
          ) : (
            <>
          <div className="nf-topbar-dropdown-identity">
            <button
              type="button"
              aria-label="Enlarge profile photo"
              disabled={!user?.hasProfilePhoto}
              className="nf-topbar-photo-preview-trigger nf-focusable"
              onClick={(event) => {
                const image = event.currentTarget.querySelector("img");

                if (image?.complete && image.naturalWidth > 0) {
                  setPreviewUrl(image.src);
                }
              }}
            >
              <AccountProfileAvatar
                key={avatarKey}
                hasPhoto={user?.hasProfilePhoto === true}
                initials={initials}
                size="small"
              />
            </button>

            <div className="min-w-0">
              <p className="nf-text-primary truncate text-sm font-semibold">
                {displayName}
              </p>

              <p className="nf-text-muted break-all text-xs">
                {user?.email}
              </p>
            </div>
          </div>

          <div className="nf-topbar-dropdown-divider" />

          <Link
            to="/account"
            className="nf-topbar-dropdown-item nf-focusable"
            onClick={() => setOpen(false)}
          >
            <UserRound size={18} aria-hidden="true" />
            My account
          </Link>

          <Link
            to="/security"
            className="nf-topbar-dropdown-item nf-focusable"
            onClick={() => setOpen(false)}
          >
            <ShieldCheck size={18} aria-hidden="true" />
            Security settings
          </Link>

{restoreRememberedSession && (
            <button
              type="button"
              disabled={loggingOut}
              className="nf-topbar-dropdown-item nf-focusable"
              onClick={() => setSwitchPanelOpen(true)}
            >
              <UsersRound size={18} aria-hidden="true" />
              Switch account
            </button>
          )}
          {beginAddAccount && (
            <button
              type="button"
              disabled={loggingOut}
              className="nf-topbar-dropdown-item nf-focusable"
              onClick={handleAddAccount}
            >
              <UserRoundPlus size={18} aria-hidden="true" />
              Add another account
            </button>
          )}

          <div className="nf-topbar-dropdown-divider" />

          <button
            type="button"
            disabled={loggingOut}
            onClick={() => void handleLogout()}
            className="nf-topbar-dropdown-item nf-topbar-signout nf-focusable"
          >
            {loggingOut ? (
              <LoaderCircle
                size={18}
                className="animate-spin"
                aria-hidden="true"
              />
            ) : (
              <LogOut size={18} aria-hidden="true" />
            )}

            {loggingOut ? "Signing out..." : "Sign out"}
          </button>

          {error && (
            <p role="alert" className="px-3 py-2 text-xs text-red-500">
              {error}
            </p>
          )}
            </>
          )}
        </div>
      )}

      {previewUrl && (
        <ProfilePhotoPreviewDialog
          photoUrl={previewUrl}
          onClose={() => setPreviewUrl(null)}
        />
      )}
    </div>
  );
}
