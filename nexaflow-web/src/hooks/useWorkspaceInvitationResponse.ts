import { useEffect, useRef, useState } from "react";

import {
  workspaceInvitationService,
} from "../services/workspaceInvitationService";

import {
  getWorkspaceInvitationRevision,
} from "../services/workspaceInvitationVerificationSession";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
} from "../services/apiSecurity/sessionEvents";

import {
  captureAccountSessionRevision,
} from "../services/apiSecurity/accountSessionSelection";

import type {
  WorkspaceInvitationCredentials,
  WorkspaceInvitationPreview,
} from "../types/workspaceInvitation";

type PreviewState =
  | { status: "loading" }
  | { status: "error" }
  | {
      status: "ready";
      preview: WorkspaceInvitationPreview;
      generation: number;
      accountRevision: number;
    };

export default function useWorkspaceInvitationResponse(
  credentials: WorkspaceInvitationCredentials,
  revision: number,
  onCompleted: (status: "Accepted" | "Declined") => void,
) {
  const { invitationId, token } = credentials;

  const [previewState, setPreviewState] =
    useState<PreviewState>({ status: "loading" });

  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState("");

  const active = useRef(false);
  const submission = useRef(false);

  useEffect(() => {
    active.current = true;

    return () => {
      active.current = false;
    };
  }, []);

  useEffect(() => {
    let current = true;

    const generation = captureSessionGeneration();
    const accountRevision = captureAccountSessionRevision();

    function isCurrent() {
      return (
        current &&
        isCurrentSessionGeneration(generation) &&
        accountRevision === captureAccountSessionRevision() &&
        revision === getWorkspaceInvitationRevision()
      );
    }

    workspaceInvitationService
      .preview(invitationId, token)
      .then((preview) => {
        if (!isCurrent()) return;

        if (preview.invitationId !== invitationId) {
          setPreviewState({ status: "error" });
          return;
        }

        setPreviewState({
          status: "ready",
          preview,
          generation,
          accountRevision,
        });
      })
      .catch(() => {
        if (isCurrent()) {
          setPreviewState({ status: "error" });
        }
      });

    return () => {
      current = false;
    };
  }, [invitationId, token, revision]);

  async function respond(accept: boolean) {
    if (
      submission.current ||
      previewState.status !== "ready" ||
      !isCurrentSessionGeneration(previewState.generation) ||
      previewState.accountRevision !== captureAccountSessionRevision() ||
      (accept && previewState.preview.alreadyMember) ||
      revision !== getWorkspaceInvitationRevision()
    ) {
      return;
    }

    const generation = captureSessionGeneration();
    const accountRevision = captureAccountSessionRevision();

    function isCurrent() {
      return (
        active.current &&
        isCurrentSessionGeneration(generation) &&
        accountRevision === captureAccountSessionRevision() &&
        revision === getWorkspaceInvitationRevision()
      );
    }

    submission.current = true;
    setSubmitting(true);
    setError("");

    try {
      const result = await workspaceInvitationService.respond(
        invitationId,
        token,
        accept,
      );

      if (!isCurrent()) return;

      if (result.status !== (accept ? "Accepted" : "Declined")) {
        setError("Unable to confirm the invitation response.");
        return;
      }

      onCompleted(result.status);
    } catch {
      if (isCurrent()) {
        setError(
          "Unable to respond to this invitation. It may no longer be available.",
        );
      }
    } finally {
      submission.current = false;

      if (isCurrent()) {
        setSubmitting(false);
      }
    }
  }

  return {
    previewState,
    submitting,
    error,
    respond,
  };
}
