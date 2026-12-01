import { useState, useSyncExternalStore } from "react";
import { Link, useNavigate } from "react-router";
import { MailCheck, ShieldCheck } from "lucide-react";

import Button from "../components/ui/Button";
import VerificationLayout from "../components/account/VerificationLayout";

import WorkspaceInvitationResponseForm
  from "../components/workspaces/WorkspaceInvitationResponseForm";

import { useAuth } from "../context/AuthContext";
import useSessionGeneration from "../hooks/useSessionGeneration";

import {
  captureAccountSessionRevision,
} from "../services/apiSecurity/accountSessionSelection";

import { PageLoader, SessionError } from "../routes/RouteStates";

import {
  getWorkspaceInvitation,
  getWorkspaceInvitationRevision,
  subscribeToWorkspaceInvitation,
  clearWorkspaceInvitation,
  WORKSPACE_INVITATION_PATH,
} from "../services/workspaceInvitationVerificationSession";

export default function WorkspaceInvitation() {
  const { status, user, refreshSession } = useAuth();
  const navigate = useNavigate();

  const generation = useSessionGeneration();

  const revision = useSyncExternalStore(
    subscribeToWorkspaceInvitation,
    getWorkspaceInvitationRevision,
  );

  const credentials = getWorkspaceInvitation();

  const [completion, setCompletion] = useState<{
    status: "Accepted" | "Declined";
    revision: number;
    userId: string;
    accountRevision: number;
    sessionId: string;
  } | null>(null);

  function cancel() {
    if (credentials) {
      clearWorkspaceInvitation(credentials);
    }

    navigate(
      status === "authenticated" ? "/workspaces" : "/login",
      { replace: true },
    );
  }

  function complete(result: "Accepted" | "Declined") {
    if (
      !credentials ||
      !user ||
      revision !== getWorkspaceInvitationRevision()
    ) {
      return;
    }

    clearWorkspaceInvitation(credentials);

    setCompletion({
      status: result,
      revision: getWorkspaceInvitationRevision(),
      userId: user.id,
      accountRevision: captureAccountSessionRevision(),
      sessionId: user.sessionId,
    });

    if (result === "Accepted") {
      void refreshSession();
    }
  }

  if (status === "loading") return <PageLoader />;
  if (status === "error") return <SessionError />;

  if (
    !credentials &&
    completion?.revision === revision &&
    completion.userId === user?.id &&
    status === "authenticated" &&
    completion.sessionId === user?.sessionId &&
    completion.accountRevision === captureAccountSessionRevision()
  ) {
    return (
      <VerificationLayout>
        <MailCheck
          size={36}
          className="text-emerald-500"
          aria-hidden="true"
        />

        <h1 className="nf-text-primary text-2xl font-bold">
          Invitation {completion.status.toLowerCase()}
        </h1>

        <Link
          to="/workspaces"
          replace
          className="nf-button-primary nf-focusable rounded-xl px-5 py-3 text-sm font-semibold"
        >
          Go to Workspaces
        </Link>
      </VerificationLayout>
    );
  }

  return (
    <VerificationLayout>
      <ShieldCheck
        size={36}
        className="text-indigo-500"
        aria-hidden="true"
      />

      <h1 className="nf-text-primary text-2xl font-bold">
        Workspace Invitation
      </h1>

      {!credentials ? (
        <>
          <p className="nf-text-secondary text-sm">
            Invitation link unavailable.
            Open the original invitation from your email.
          </p>

          <Button variant="outline" onClick={cancel}>
            Continue
          </Button>
        </>
      ) : status !== "authenticated" || !user ? (
        <>
          <p className="nf-text-secondary text-sm">
            Sign in using the verified email address that
            received this invitation.
          </p>

          <Link
            to="/login"
            state={{ from: WORKSPACE_INVITATION_PATH }}
            replace
            className="nf-button-primary nf-focusable rounded-xl px-5 py-3 text-sm font-semibold"
          >
            Continue to sign in
          </Link>

          <Button variant="outline" onClick={cancel}>
            Cancel
          </Button>
        </>
      ) : (
        <WorkspaceInvitationResponseForm
          key={`${user.id}:${generation}:${revision}`}
          credentials={credentials}
          revision={revision}
          email={user.email}
          onCompleted={complete}
          onCancel={cancel}
        />
      )}
    </VerificationLayout>
  );
}
