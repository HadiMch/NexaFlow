import { useEffect, useRef, useState } from "react";

import {
  executeOwnershipTransferAction,
} from "../../services/executeOwnershipTransferAction";

import {
  captureOwnershipTransferScope,
  isOwnershipTransferScopeCurrent,
} from "../../utils/ownershipTransferSessionScope";

import {
  getOwnershipTransferError,
} from "../../utils/workspaceOwnershipTransferErrors";

import type {
  OwnershipTransferAction,
} from "../../types/workspaceOwnershipTransferAction";

export default function useOwnershipTransferAction(
  workspaceId: string,
  currentUserId: string,
  onRefresh: () => void,
  onCompleted: () => Promise<void>,
) {
  const lifetime = useRef(0);
  const submission = useRef(false);
  const synchronizationBlocked = useRef(false);

  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  useEffect(() => {
    lifetime.current += 1;

    return () => {
      lifetime.current += 1;
    };
  }, [workspaceId, currentUserId]);

  async function execute(
    action: OwnershipTransferAction,
  ): Promise<boolean> {
    if (submission.current || synchronizationBlocked.current || !currentUserId) return false;

    const scope = captureOwnershipTransferScope();
    const currentLifetime = lifetime.current;

    function isCurrent() {
      return (
        lifetime.current === currentLifetime &&
        isOwnershipTransferScopeCurrent(scope)
      );
    }

    submission.current = true;
    setSubmitting(true);
    setError("");
    setSuccess("");

    try {
      try {
        await executeOwnershipTransferAction(workspaceId, action);
      } catch (failure: unknown) {
        if (isCurrent()) {
          setError(getOwnershipTransferError(failure));
          onRefresh();
        }

        return false;
      }

      if (!isCurrent()) return false;

      onRefresh();

      try {
        await onCompleted();

        if (isCurrent()) {
          setSuccess(
            action.type === "issue"
              ? "Ownership transfer requested successfully. The recipient must accept before ownership changes."
              : action.type === "cancel"
                ? "Ownership transfer cancelled successfully."
                : action.type === "decline"
                  ? "Ownership transfer declined successfully."
                  : "Workspace ownership accepted successfully.",
          );
        }
      } catch {
        if (isCurrent()) {
          synchronizationBlocked.current = true;
          setSuccess("Ownership operation completed.");
          setError(
            "Synchronization failed. Refresh the page before continuing.",
          );
        }
      }

      return isCurrent();
    } finally {
      submission.current = false;

      if (isCurrent()) {
        setSubmitting(false);
      }
    }
  }

  return { execute, submitting, error, success };
}
