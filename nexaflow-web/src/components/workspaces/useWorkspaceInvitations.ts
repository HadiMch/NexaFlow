import { useCallback, useEffect, useRef, useState } from "react";

import {
  workspaceInvitationService,
} from "../../services/workspaceInvitationService";

import type {
  WorkspaceInvitation,
} from "../../types/workspaceInvitation";

interface LoadState {
  key: string;
  status: "loading" | "success" | "error";
  invitations: WorkspaceInvitation[];
}

export default function useWorkspaceInvitations(
  workspaceId: string,
) {
  const [revision, setRevision] = useState(0);
  const [offset, setOffset] = useState(0);
  const requestKey = `${workspaceId}:${revision}:${offset}`;

  const [loadState, setLoadState] = useState<LoadState>(() => ({
    key: requestKey,
    status: "loading",
    invitations: [],
  }));

  const active = useRef(false);
  const revokingRef = useRef(false);

  const [revoking, setRevoking] = useState(false);
  const [actionError, setActionError] = useState("");

  useEffect(() => {
    active.current = true;

    return () => {
      active.current = false;
    };
  }, []);

  useEffect(() => {
    let current = true;

    const request = offset === 0
      ? workspaceInvitationService.getAll(workspaceId)
      : workspaceInvitationService.getAll(workspaceId, offset);

    request
      .then((invitations) => {
        if (!current) return;

        setLoadState({
          key: requestKey,
          status: "success",
          invitations,
        });
      })
      .catch(() => {
        if (!current) return;

        setLoadState({
          key: requestKey,
          status: "error",
          invitations: [],
        });
      });

    return () => {
      current = false;
    };
  }, [workspaceId, requestKey, offset]);

  const refresh = useCallback(() => {
    setOffset(0);
    setActionError("");
    setRevision((previous) => previous + 1);
  }, []);

  async function revoke(invitationId: string): Promise<boolean> {
    if (revokingRef.current) return false;

    revokingRef.current = true;
    setRevoking(true);
    setActionError("");

    try {
      await workspaceInvitationService.revoke(
        workspaceId,
        invitationId,
      );

      if (!active.current) return false;

      refresh();
      return true;
    } catch {
      if (active.current) {
        setActionError(
          "Unable to revoke this invitation. Refresh the list and try again.",
        );
      }

      return false;
    } finally {
      revokingRef.current = false;

      if (active.current) {
        setRevoking(false);
      }
    }
  }

  const isCurrent = loadState.key === requestKey;

  const canGoNext =
    isCurrent &&
    loadState.status === "success" &&
    loadState.invitations.length === 100 &&
    offset < 100000;

  function nextPage() {
    if (!canGoNext || revoking) return;

    setActionError("");
    setOffset(offset + 100);
  }

  function previousPage() {
    if (offset === 0 || revoking) return;

    setActionError("");
    setOffset(Math.max(0, offset - 100));
  }

  return {
    page: Math.floor(offset / 100) + 1,
    canGoNext,
    canGoPrevious: offset > 0,
    nextPage,
    previousPage,
    invitations: isCurrent ? loadState.invitations : [],
    loading: !isCurrent || loadState.status === "loading",
    error: isCurrent && loadState.status === "error",
    actionError,
    revoking,
    refresh,
    revoke,
  };
}
