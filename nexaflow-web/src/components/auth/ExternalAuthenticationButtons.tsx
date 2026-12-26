import { useEffect, useState } from "react";
import { LoaderCircle } from "lucide-react";
import {
  externalAuthenticationService,
  type ExternalAuthenticationProviders,
  type ExternalAuthenticationProvider,
} from "../../services/externalAuthenticationService";

interface Props {
  rememberMe: boolean;
  returnPath: string;
  disabled: boolean;
}

function GoogleLogo() {
  return (
    <svg viewBox="0 0 24 24" width="20" height="20" aria-hidden="true">
      <path fill="#4285F4" d="M23.49 12.27c0-.79-.07-1.54-.2-2.27H12v4.3h6.44a5.5 5.5 0 0 1-2.39 3.61v2.95h3.87c2.27-2.09 3.57-5.17 3.57-8.59z"/>
      <path fill="#34A853" d="M12 24c3.24 0 5.96-1.08 7.95-2.92l-3.87-2.95c-1.08.72-2.46 1.15-4.08 1.15-3.13 0-5.78-2.11-6.73-4.96H1.27v3.04A12 12 0 0 0 12 24z"/>
      <path fill="#FBBC05" d="M5.27 14.32A7.2 7.2 0 0 1 4.9 12c0-.81.14-1.59.37-2.32V6.64H1.27A12 12 0 0 0 0 12c0 1.94.46 3.77 1.27 5.36l4-3.04z"/>
      <path fill="#EA4335" d="M12 4.72c1.77 0 3.35.61 4.6 1.81l3.45-3.45C17.95 1.14 15.24 0 12 0A12 12 0 0 0 1.27 6.64l4 3.04C6.22 6.83 8.87 4.72 12 4.72z"/>
    </svg>
  );
}

function MicrosoftLogo() {
  return (
    <svg viewBox="0 0 24 24" width="20" height="20" aria-hidden="true">
      <rect x="1" y="1" width="10" height="10" fill="#F25022" />
      <rect x="13" y="1" width="10" height="10" fill="#7FBA00" />
      <rect x="1" y="13" width="10" height="10" fill="#00A4EF" />
      <rect x="13" y="13" width="10" height="10" fill="#FFB900" />
    </svg>
  );
}

export default function ExternalAuthenticationButtons({
  rememberMe,
  returnPath,
  disabled,
}: Props) {
  const [providers, setProviders] =
    useState<ExternalAuthenticationProviders | null>(null);

  const [loadState, setLoadState] =
    useState<"loading" | "ready" | "unavailable">("loading");

  const [activeProvider, setActiveProvider] =
    useState<ExternalAuthenticationProvider | null>(null);

  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;

    void externalAuthenticationService
      .getProviders()
      .then((result) => {
        if (!active) return;
        setProviders(result);
        setLoadState("ready");
      })
      .catch(() => {
        if (!active) return;
        setLoadState("unavailable");
      });

    return () => {
      active = false;
    };
  }, []);

  // A browser Back action can restore this page from the back-forward cache.
  // Clear the pending provider state so neither icon remains stuck loading.
  useEffect(() => {
    const handlePageShow = () => {
      setActiveProvider(null);
      setError(null);
    };

    window.addEventListener("pageshow", handlePageShow);

    return () => {
      window.removeEventListener("pageshow", handlePageShow);
    };
  }, []);

  if (
    loadState === "ready" &&
    providers &&
    !providers.google &&
    !providers.microsoft
  ) {
    return null;
  }

  const start = (provider: ExternalAuthenticationProvider) => {
    if (disabled || activeProvider) return;

    setError(null);
    setActiveProvider(provider);

    try {
      externalAuthenticationService.start(
        provider,
        rememberMe,
        returnPath,
      );
    } catch {
      setActiveProvider(null);
      setError(
        "We couldn't start external sign-in. Please try again or use your email and password.",
      );
    }
  };

  const buttonClass =
    "nf-auth-provider-button nf-focusable flex h-12 w-12 shrink-0 items-center justify-center rounded-xl border p-0 disabled:cursor-not-allowed";

  return (
    <section
      className="mt-3 space-y-2"
      aria-label="External sign-in options"
    >
      <div className="flex items-center gap-3">
        <span
          className="h-px flex-1"
          style={{ background: "var(--nf-border)" }}
        />
        <span className="nf-text-muted text-xs">
          Or continue with
        </span>
        <span
          className="h-px flex-1"
          style={{ background: "var(--nf-border)" }}
        />
      </div>



      {loadState === "unavailable" && (
        <p
          role="note"
          aria-live="polite"
          className="nf-text-muted rounded-xl border px-4 py-3 text-center text-xs leading-relaxed"
          style={{ borderColor: "var(--nf-border)" }}
        >
          Google and Microsoft sign-in are temporarily unavailable.
          You can still sign in using your email and password.
        </p>
      )}

      {loadState === "ready" && providers && (
        <div className="flex items-center justify-center gap-3">
          {providers.google && (
            <button
              type="button"
              disabled={disabled || activeProvider !== null}
              aria-busy={activeProvider === "google"}
              aria-label={activeProvider === "google" ? "Connecting to Google" : "Continue with Google"}
              title="Continue with Google"
              onClick={() => start("google")}
              className={buttonClass}
              style={{ borderColor: "var(--nf-border)" }}
            >
              {activeProvider === "google" ? (
                <LoaderCircle size={19} className="animate-spin" aria-hidden="true" />
              ) : (
                <GoogleLogo />
              )}
            </button>
          )}

          {providers.microsoft && (
            <button
              type="button"
              disabled={disabled || activeProvider !== null}
              aria-busy={activeProvider === "microsoft"}
              aria-label={activeProvider === "microsoft" ? "Connecting to Microsoft" : "Continue with Microsoft"}
              title="Continue with Microsoft"
              onClick={() => start("microsoft")}
              className={buttonClass}
              style={{ borderColor: "var(--nf-border)" }}
            >
              {activeProvider === "microsoft" ? (
                <LoaderCircle size={19} className="animate-spin" aria-hidden="true" />
              ) : (
                <MicrosoftLogo />
              )}
            </button>
          )}
        </div>
      )}

      {error && (
        <p
          role="alert"
          className="rounded-xl border px-4 py-3 text-center text-xs leading-relaxed"
          style={{
            borderColor: "var(--nf-danger, #dc2626)",
            color: "var(--nf-danger, #dc2626)",
          }}
        >
          {error}
        </p>
      )}
    </section>
  );
}