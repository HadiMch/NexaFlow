import { getPreviousAccountSession } from "../services/accountAdditionSession";
import ExternalAuthenticationButtons from "../components/auth/ExternalAuthenticationButtons";
import useRememberedAccounts from "../hooks/useRememberedAccounts";
import RememberedAccountsPanel from "../components/auth/RememberedAccountsPanel";
import AuthLayout from "../components/auth/AuthLayout";
import MfaLoginForm from "../components/account/MfaLoginForm";
import { getMfaLoginError } from "../utils/mfaLoginErrors";

import { useEffect, useRef, useState, type FormEvent } from "react";
import { Link, useLocation, useNavigate } from "react-router";
import { LoaderCircle, Fingerprint, Eye, EyeOff, UserRound } from "lucide-react";

import { useAuth } from "../context/AuthContext";
import useLoginLockout from "../hooks/useLoginLockout";
import { getLoginError } from "../utils/loginErrors";
import { getExternalAuthenticationError } from "../utils/externalAuthenticationErrors";
import { accountPasskeyService } from "../services/accountPasskeyService";

interface LoginLocationState {
  from?: string;
}

function formatLockoutDuration(remainingSeconds: number): string {
  const total = Math.max(0, Math.ceil(remainingSeconds));
  const minutes = Math.floor(total / 60);
  const seconds = total % 60;

  const duration = [
    ...(minutes > 0 ? [`${minutes} ${minutes === 1 ? "minute" : "minutes"}`] : []),
    ...(seconds > 0 ? [`${seconds} ${seconds === 1 ? "second" : "seconds"}`] : []),
  ];

  return duration.join(" and ") || "a few seconds";
}

function getDisplayedLoginError(
  message: string,
  isLockedOut: boolean,
  remainingSeconds: number,
): string {
  if (!message.startsWith("Too many unsuccessful sign-in attempts.")) {
    return message;
  }

  if (!isLockedOut) {
    return "Too many unsuccessful sign-in attempts. You can try signing in again.";
  }

  return `Too many unsuccessful sign-in attempts. Please try again in ${formatLockoutDuration(remainingSeconds)}.`;
}
export default function Login() {
  const { login, loginWithPasskey, restoreRememberedSession, cancelAddAccount, status, mfaPending, mfaExpiresAt, beginExternalMfa, completeMfa, cancelMfa } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const externalMfaExchange = useRef<Promise<void> | null>(null);
  const externalMfaHandoff =
    new URLSearchParams(location.search).get(
      "externalAuthentication",
    ) === "mfa-required";

  const rememberedAccounts = useRememberedAccounts();
  const [rememberMe, setRememberMe] = useState(false);
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState(() => getExternalAuthenticationError(location.search) ?? "");
  const [showRememberedAccountsEmptyState, setShowRememberedAccountsEmptyState] = useState(true);
  const hasNoRememberedAccounts =
    rememberedAccounts.loaded && rememberedAccounts.accounts.length === 0;
  const { remainingSeconds, isLockedOut, startLockout } = useLoginLockout();

  useEffect(() => {
    if (!error) {
      return;
    }

    const timeout = window.setTimeout(() => {
      setError("");
    }, 8000);

    return () => window.clearTimeout(timeout);
  }, [error]);

  useEffect(() => {
    if (!hasNoRememberedAccounts || !showRememberedAccountsEmptyState) {
      return;
    }

    const timeout = window.setTimeout(() => {
      setShowRememberedAccountsEmptyState(false);
    }, 8000);

    return () => window.clearTimeout(timeout);
  }, [hasNoRememberedAccounts, showRememberedAccountsEmptyState]);


  const locationState = location.state as LoginLocationState | null;
  const requestedPath = locationState?.from;

  const redirectTo =
    typeof requestedPath === "string" &&
    requestedPath.startsWith("/") &&
    !requestedPath.startsWith("//") &&
    !requestedPath.startsWith("/\\")
      ? requestedPath
      : "/";

  // Exchange the one-time external MFA cookie only after
  // anonymous session verification has completed.
  useEffect(() => {
    const parameters = new URLSearchParams(location.search);
    const callback = parameters.get("externalAuthentication");

    if (!callback) {
      return;
    }

    function clearCallback() {
      parameters.delete("externalAuthentication");

      const remainingQuery = parameters.toString();

      navigate(
        {
          pathname: location.pathname,
          search: remainingQuery ? `?${remainingQuery}` : "",
          hash: location.hash,
        },
        {
          replace: true,
          state: location.state,
        },
      );
    }

    if (callback !== "mfa-required") {
      clearCallback();
      return;
    }

    if (status !== "anonymous") {
      return;
    }

    // React StrictMode and rerenders must not consume
    // the handoff cookie more than once.
    externalMfaExchange.current ??=
      beginExternalMfa?.() ??
      Promise.reject(new Error("External MFA is unavailable."));

    let active = true;

    void externalMfaExchange.current.then(
      () => {
        if (active) {
          clearCallback();
        }
      },
      () => {
        if (active) {
          setError("Verification expired or unavailable. Please sign in again.");
          clearCallback();
        }
      },
    );

    return () => {
      active = false;
    };
  }, [
    location.search,
    location.pathname,
    location.hash,
    location.state,
    navigate,
    status,
    beginExternalMfa,
  ]);

  // Navigate only when authentication state confirms success.
  // A superseded login promise must not trigger navigation.
  useEffect(() => {
    if (status === "authenticated") {
      navigate(redirectTo, { replace: true });
    }
  }, [status, navigate, redirectTo]);

  useEffect(() => {
    if (!mfaPending || !mfaExpiresAt || !cancelMfa || submitting) {
      return;
    }

    const remaining = Math.max(
      0,
      Date.parse(mfaExpiresAt) - Date.now(),
    );

    const timer = window.setTimeout(() => {
      cancelMfa();
      setError("Verification expired. Please sign in again.");
    }, remaining);

    return () => window.clearTimeout(timer);
  }, [mfaPending, mfaExpiresAt, cancelMfa, submitting]);

  async function handleMfaVerification(
    code: string,
    useRecoveryCode: boolean,
  ) {
    if (
      submitting ||
      isLockedOut ||
      !completeMfa
    ) {
      return;
    }

    setSubmitting(true);
    setError("");

    try {
      await completeMfa(code, useRecoveryCode);
    } catch (requestError) {
      const result = getMfaLoginError(requestError);

      if (result.lockoutSeconds !== undefined) {
        startLockout(result.lockoutSeconds);
      }

      setError(result.message);
    } finally {
      setSubmitting(false);
    }
  }

  function handleMfaCancel() {
    cancelMfa?.();
    setShowPassword(false);
    setPassword("");
    setError("");
  }

  async function handlePasskeySignIn() {
    if (submitting || status === "loading" || isLockedOut) {
      return;
    }

    setSubmitting(true);
    setError("");

    try {
      setShowPassword(false);
      rememberedAccounts.clear();
      if (rememberMe) {
        await loginWithPasskey?.(true);
      } else {
        await loginWithPasskey?.();
      }
    } catch (requestError) {
      const cancelled =
        (requestError instanceof Error &&
          requestError.message === "Passkey sign-in was cancelled.") ||
        (typeof DOMException !== "undefined" &&
          requestError instanceof DOMException &&
          (requestError.name === "NotAllowedError" ||
            requestError.name === "AbortError"));

      if (cancelled) {
        setError("");
        return;
      }

      setError(
        "We couldn't verify this passkey. Please try again or sign in with your email and password.",
      );
    } finally {
      setSubmitting(false);
    }
  }
  async function handleRememberedAccount(sessionId: string) {
    if (
      submitting ||
      status !== "anonymous" ||
      isLockedOut ||
      mfaPending ||
      !restoreRememberedSession
    ) {
      return;
    }

    setSubmitting(true);
    setError("");
    setPassword("");
    setShowPassword(false);
    setRememberMe(false);

    try {
      rememberedAccounts.clear();
      await restoreRememberedSession(sessionId);
    } catch {
      rememberedAccounts.clear();
      setError(
        "Unable to restore this account. Please sign in again.",
      );
    } finally {
      setSubmitting(false);
    }
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (submitting || status === "loading" || isLockedOut) {
      return;
    }

    setSubmitting(true);
    setError("");

    try {
      setShowPassword(false);
      rememberedAccounts.clear();
      await login({
        email: email.trim(),
        password,
        ...(rememberMe ? { rememberMe: true } : {}),
      });

      setPassword("");

      // Navigation is handled by the authenticated-status effect.
    } catch (requestError) {
      const result = getLoginError(requestError);

      if (result.lockoutSeconds !== undefined) {
        startLockout(result.lockoutSeconds);
      }

      setError(result.message);
    } finally {
      setSubmitting(false);
    }
  }

  async function handleCancelAccountAddition() {
    if (submitting || !cancelAddAccount) return;

    setSubmitting(true);
    setPassword("");
    setError("");

    try {
      cancelMfa?.();
      await cancelAddAccount();
      navigate("/", { replace: true });
    } catch {
      setError("Your previous session is unavailable. Please sign in again.");
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <AuthLayout>
        {getPreviousAccountSession() && cancelAddAccount && !mfaPending && (
          <button
            type="button"
            disabled={submitting}
            onClick={() => void handleCancelAccountAddition()}
            className="nf-focusable mb-3 text-sm font-semibold hover:underline"
            style={{ color: "var(--nf-primary-text)" }}
          >
            ← Back to your account
          </button>
        )}
        <header className="nf-auth-login-heading mb-5 text-center">
          <h1 className="nf-auth-login-title text-3xl font-bold tracking-tight sm:text-4xl">
            Welcome to NexaFlow
          </h1>
        </header>

        <div
          className="nf-auth-login-card rounded-2xl border p-6 shadow-sm sm:p-6"
          style={{
            background: "var(--nf-surface)",
            borderColor: "var(--nf-border)",
          }}
        >
          {externalMfaHandoff ? (
            <p role="status" className="nf-text-muted text-center">
              Preparing two-step verification...
            </p>
          ) : mfaPending ? (
            <MfaLoginForm
              submitting={submitting}
              disabled={isLockedOut}
              remainingSeconds={remainingSeconds}
              error={error}
              onVerify={handleMfaVerification}
              onCancel={handleMfaCancel}
            />
          ) : (
          <>
          <form onSubmit={handleSubmit} className="nf-auth-login-form space-y-3" aria-busy={submitting}>
            <div>
              <label
                htmlFor="login-email"
                className="nf-auth-field-label mb-2 block text-sm font-medium"
              >
                Email address
              </label>

              <input
                id="login-email"
                type="email"
                autoComplete="username"
                required
                maxLength={255}
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                disabled={submitting || isLockedOut}
                className="nf-auth-field nf-focusable w-full rounded-xl border px-4 py-2.5 text-sm"
                style={{
                  background: "var(--nf-background)",
                  borderColor: "var(--nf-border)",
                  color: "var(--nf-text)",
                }}
                placeholder="you@example.com"
              />
            </div>

            <div>
              <div className="mb-2">
                <label
                  htmlFor="login-password"
                  className="nf-auth-field-label text-sm font-medium"
                >
                  Password
                </label>
              </div>

              <div className="relative">
                <input
                id="login-password"
                type={showPassword ? "text" : "password"}
                autoComplete="current-password"
                required
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                disabled={submitting || isLockedOut}
                className="nf-auth-field nf-focusable w-full rounded-xl border px-4 py-2.5 pr-12 text-sm"
                style={{
                  background: "var(--nf-background)",
                  borderColor: "var(--nf-border)",
                  color: "var(--nf-text)",
                }}
                placeholder="Enter your password"
              />
                <button
                  type="button"
                  aria-label={showPassword ? "Hide password" : "Show password"} aria-pressed={showPassword}
                  disabled={submitting || isLockedOut}
                  onClick={() => setShowPassword((previous) => !previous)}
                  className="nf-auth-password-toggle nf-focusable absolute inset-y-0 right-0 flex items-center px-4 disabled:opacity-50"
                  style={{ color: "var(--nf-text-muted)" }}
                >
                  {showPassword ? (
                    <EyeOff size={18} aria-hidden="true" />
                  ) : (
                    <Eye size={18} aria-hidden="true" />
                  )}
                </button>
              </div>
              <div className="mt-2 flex justify-end">
                <Link
                  to="/forgot-password"
                  className="nf-focusable text-xs font-semibold hover:underline"
                  style={{ color: "var(--nf-primary-text)" }}
                >
                  Forgot your password?
                </Link>
              </div>
            </div>

            <div className="space-y-1">
              <label className="nf-auth-remember-option flex cursor-pointer items-center gap-2.5 text-sm font-medium">
                <input
                  type="checkbox"
                  checked={rememberMe}
                  onChange={(event) => setRememberMe(event.target.checked)}
                  disabled={submitting || isLockedOut}
                  className="nf-focusable h-4 w-4 rounded"
                  style={{ accentColor: "var(--nf-primary)" }}

                />
                Remember me on this device
              </label>


            </div>

            {error && (
              <div
                role="alert" id="login-error" aria-live="assertive"
                className="rounded-xl border px-4 py-3 text-sm"
                style={{
                  background: "var(--nf-danger-soft)",
                  borderColor: "var(--nf-danger)",
                  color: "var(--nf-danger)",
                }}
              >
                {getDisplayedLoginError(error, isLockedOut, remainingSeconds)}
              </div>
            )}

            {isLockedOut && (
              <p
                role="status"
                aria-live="polite"
                className="nf-text-muted text-center text-sm"
              >
                Sign-in is temporarily paused. You can try again in{" "}
                {formatLockoutDuration(remainingSeconds)}.
              </p>
            )}
            <button
              type="submit"
              disabled={submitting || status === "loading" || isLockedOut}
              className="nf-auth-submit nf-button-primary nf-focusable flex w-full items-center justify-center gap-2 rounded-xl px-5 py-3 text-sm font-semibold disabled:cursor-not-allowed disabled:opacity-60"
            >
              {submitting ? (
                <>
                  <LoaderCircle
                    size={18}
                    className="animate-spin"
                    aria-hidden="true"
                  />
                  Signing in...
                </>
              ) : (
                "Sign in"
              )}
            </button>

            {accountPasskeyService.isSupported() && (
              <button
                type="button"
                disabled={submitting || status === "loading" || isLockedOut}
                onClick={() => void handlePasskeySignIn()}
                className="nf-auth-passkey nf-focusable flex w-full items-center justify-center gap-2 rounded-xl border px-5 py-3 text-sm font-semibold disabled:cursor-not-allowed disabled:opacity-60"
                style={{ borderColor: "var(--nf-border)" }}
              >
                <Fingerprint size={18} aria-hidden="true" />
                Continue with a passkey
              </button>
            )}
            {restoreRememberedSession && (
              <div className="space-y-2">
                <button
                  type="button"
                  disabled={
                    submitting ||
                    isLockedOut ||
                    status !== "anonymous" ||
                    rememberedAccounts.loading
                  }
                  onClick={() => { setShowRememberedAccountsEmptyState(true); void rememberedAccounts.load(); }}
                  className="nf-auth-remembered-button nf-focusable flex w-full items-center justify-center gap-2 rounded-xl border px-4 py-2.5
                    text-sm font-medium hover:underline
                    disabled:cursor-not-allowed disabled:opacity-50"
                  style={{ color: "var(--nf-primary-text)" }}
                >
                  <span className="inline-flex items-center justify-center gap-2">
                    <UserRound size={16} aria-hidden="true" />
                    {rememberedAccounts.loading
                      ? "Finding remembered accounts..."
                      : "Use a remembered account"}
                  </span>
                </button>

                {rememberedAccounts.error && (
                  <p role="alert" id="login-error" aria-live="assertive" className="nf-text-muted text-center text-xs">
                    {rememberedAccounts.error}
                  </p>
                )}

                {showRememberedAccountsEmptyState && hasNoRememberedAccounts && (
                    <p role="status" className="nf-text-muted text-center text-xs">
                      No remembered accounts are available on this device.
                    </p>
                  )}

                <RememberedAccountsPanel
                  accounts={rememberedAccounts.accounts}
                  disabled={submitting || isLockedOut || status !== "anonymous"}
                  onSelect={(sessionId) => void handleRememberedAccount(sessionId)}
                />
              </div>
            )}

          </form>
          <ExternalAuthenticationButtons
            rememberMe={rememberMe}
            returnPath={redirectTo}
            disabled={submitting || status === "loading" || isLockedOut}
          />
          </>
          )}

        </div>

        <div className="nf-auth-register-prompt mt-5 text-center text-base">
          <span className="nf-text-muted">New to NexaFlow?</span>{" "}
          <Link
            to="/register"
            className="nf-focusable text-base font-bold hover:underline"
            style={{ color: "var(--nf-primary-text)" }}
          >
            Create an account
          </Link>
        </div>


    </AuthLayout>
  );
}
