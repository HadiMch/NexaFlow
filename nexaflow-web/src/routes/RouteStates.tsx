import { Link } from "react-router";
import { useAuth } from "../context/AuthContext";

export function PageLoader() {
  return (
    <div
      role="status"
      aria-live="polite"
      className="flex min-h-[45vh] flex-col items-center justify-center gap-4"
    >
      <div
        className="h-10 w-10 animate-spin rounded-full border-4 border-slate-200 border-t-indigo-600 dark:border-slate-700 dark:border-t-indigo-400"
        aria-hidden="true"
      />

      <p className="nf-text-muted text-sm font-medium">Loading workspace...</p>
    </div>
  );
}

export function SessionError() {
  const { refreshSession } = useAuth();

  return (
    <div className="flex min-h-screen flex-col items-center justify-center px-4 text-center">
      <h1 className="nf-text-primary text-2xl font-bold">
        Unable to verify your session
      </h1>

      <p className="nf-text-muted mt-3 max-w-md text-sm">
        NexaFlow could not contact the authentication service. Your session has
        not been cleared.
      </p>

      <button
        type="button"
        onClick={() => void refreshSession()}
        className="nf-button-primary nf-focusable mt-6 rounded-xl px-5 py-3 text-sm font-semibold"
      >
        Try again
      </button>
    </div>
  );
}

export function NoWorkspace() {
  const { user, refreshSession } = useAuth();

  return (
    <div
      className="flex min-h-screen flex-col items-center justify-center px-4 text-center"
      style={{ background: "var(--nf-background)" }}
    >
      <h1 className="nf-text-primary text-2xl font-bold">
        No workspace available
      </h1>

      <p className="nf-text-muted mt-3 max-w-md text-sm">
        {user?.email ?? "Your account"} does not currently belong to an
        available workspace. You can create your own workspace or contact
        an existing workspace owner to request access.
      </p>

      <div className="mt-6 flex flex-wrap items-center justify-center gap-3">
        <Link
          to="/workspaces"
          className="nf-button-primary nf-focusable rounded-xl px-5 py-3 text-sm font-semibold"
        >
          Create Workspace
        </Link>

        <button
          type="button"
          onClick={() => void refreshSession()}
          className="nf-button-outline nf-focusable rounded-xl px-5 py-3 text-sm font-semibold"
        >
          Check workspace access
        </button>
      </div>
    </div>
  );
}
export function NotFound() {
  return (
    <div className="flex min-h-[60vh] flex-col items-center justify-center text-center">
      <h1
        className="text-6xl font-bold"
        style={{
          color: "var(--nf-primary-text)",
        }}
      >
        404
      </h1>

      <h2 className="nf-text-primary mt-4 text-2xl font-bold">
        Page not found
      </h2>

      <p className="nf-text-muted mt-2 text-sm">
        The page you're looking for doesn't exist.
      </p>

      <Link
        to="/"
        className="nf-button-primary nf-focusable nf-motion mt-6 rounded-xl px-5 py-3 text-sm font-semibold"
      >
        Back to Dashboard
      </Link>
    </div>
  );
}
