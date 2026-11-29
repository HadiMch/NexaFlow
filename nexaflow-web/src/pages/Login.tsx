import { useEffect, useState, type FormEvent } from "react";
import { Link, useLocation, useNavigate } from "react-router";
import { LockKeyhole, LoaderCircle, ShieldCheck } from "lucide-react";

import { useAuth } from "../context/AuthContext";
import useLoginLockout from "../hooks/useLoginLockout";

interface LoginLocationState {
  from?: string;
}

export default function Login() {
  const { login, status } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState("");
  const { remainingSeconds, isLockedOut, startLockout } = useLoginLockout();

  const locationState = location.state as LoginLocationState | null;
  const requestedPath = locationState?.from;

  const redirectTo =
    typeof requestedPath === "string" &&
    requestedPath.startsWith("/") &&
    !requestedPath.startsWith("//") &&
    !requestedPath.startsWith("/\\")
      ? requestedPath
      : "/";

  // Navigate only when authentication state confirms success.
  // A superseded login promise must not trigger navigation.
  useEffect(() => {
    if (status === "authenticated") {
      navigate(redirectTo, { replace: true });
    }
  }, [status, navigate, redirectTo]);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (submitting || status === "loading" || isLockedOut) {
      return;
    }

    setSubmitting(true);
    setError("");

    try {
      await login({
        email: email.trim(),
        password,
      });

      // Navigation is handled by the authenticated-status effect.
    } catch (requestError) {
      const response =
        typeof requestError === "object" &&
        requestError !== null &&
        "response" in requestError
          ? (requestError as {
              response?: {
                status?: number;
                data?: { retryAfterSeconds?: number };
                headers?: Record<string, unknown>;
              };
            }).response
          : undefined;

      if (response?.status === 429) {
        const bodySeconds = response.data?.retryAfterSeconds;
        const headerSeconds = Number(
          response.headers?.["retry-after"],
        );

        startLockout(
          typeof bodySeconds === "number"
            ? bodySeconds
            : headerSeconds,
        );

        setError(
          "Too many unsuccessful sign-in attempts. Please wait before trying again.",
        );
      } else if (response?.status === 401) {
        setError("Invalid email or password.");
      } else {
        setError(
          "Authentication is temporarily unavailable. Please try again.",
        );
      }
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div
      className="flex min-h-screen items-center justify-center px-4 py-10"
      style={{
        background: "var(--nf-background)",
        color: "var(--nf-text-primary)",
      }}
    >
      <div className="w-full max-w-md">
        <header className="mb-8 text-center">
          <div
            className="mx-auto mb-5 flex h-16 w-16 items-center justify-center rounded-2xl"
            style={{
              background: "var(--nf-primary-subtle)",
              color: "var(--nf-primary-text)",
            }}
          >
            <LockKeyhole size={30} aria-hidden="true" />
          </div>

          <h1 className="text-3xl font-bold">Welcome to NexaFlow</h1>

          <p className="nf-text-muted mt-2 text-sm">
            Sign in to your business workspace
          </p>
        </header>

        <div
          className="rounded-2xl border p-6 shadow-sm sm:p-8"
          style={{
            background: "var(--nf-surface)",
            borderColor: "var(--nf-border)",
          }}
        >
          <form onSubmit={handleSubmit} className="space-y-5">
            <div>
              <label
                htmlFor="login-email"
                className="mb-2 block text-sm font-medium"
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
                className="nf-focusable w-full rounded-xl border px-4 py-3 text-sm"
                style={{
                  background: "var(--nf-background)",
                  borderColor: "var(--nf-border)",
                  color: "var(--nf-text-primary)",
                }}
                placeholder="you@example.com"
              />
            </div>

            <div>
              <label
                htmlFor="login-password"
                className="mb-2 block text-sm font-medium"
              >
                Password
              </label>

              <input
                id="login-password"
                type="password"
                autoComplete="current-password"
                required
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                disabled={submitting || isLockedOut}
                className="nf-focusable w-full rounded-xl border px-4 py-3 text-sm"
                style={{
                  background: "var(--nf-background)",
                  borderColor: "var(--nf-border)",
                  color: "var(--nf-text-primary)",
                }}
                placeholder="Enter your password"
              />
            </div>

            {error && (
              <div
                role="alert"
                className="rounded-xl border border-red-300 bg-red-50 px-4 py-3 text-sm text-red-700 dark:border-red-900 dark:bg-red-950/30 dark:text-red-300"
              >
                {error}
              </div>
            )}

            <button
              type="submit"
              disabled={submitting || status === "loading" || isLockedOut}
              className="nf-button-primary nf-focusable flex w-full items-center justify-center gap-2 rounded-xl px-5 py-3 text-sm font-semibold disabled:cursor-not-allowed disabled:opacity-60"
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
            {isLockedOut && (
              <p
                role="status"
                aria-live="polite"
                className="nf-text-muted text-center text-sm"
              >
                Try again in{" "}
                <span>
                  {String(Math.floor(remainingSeconds / 60)).padStart(2, "0")}:
                  {String(remainingSeconds % 60).padStart(2, "0")}
                </span>
              </p>
            )}
          </form>

          <div className="mt-5 text-center">
            <Link
              to="/forgot-password"
              className="nf-focusable text-sm font-semibold text-indigo-500"
            >
              Forgot your password?
            </Link>
          </div>
        </div>

        <p className="nf-text-muted mt-6 flex items-center justify-center gap-2 text-center text-xs">
          <ShieldCheck size={15} aria-hidden="true" />
          Secure authentication powered by NexaFlow
        </p>
      </div>
    </div>
  );
}
