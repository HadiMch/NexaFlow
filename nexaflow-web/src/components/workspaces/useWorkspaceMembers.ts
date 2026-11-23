import { useCallback, useEffect, useState } from "react";

import {
  workspaceService,
  type WorkspaceMember,
} from "../../services/workspaceService";

interface MemberLoadState {
  key: string;
  status: "loading" | "success" | "error";
  members: WorkspaceMember[];
}

export default function useWorkspaceMembers(workspaceId: string) {
  const [revision, setRevision] = useState(0);

  const requestKey = `${workspaceId}:${revision}`;

  const [loadState, setLoadState] = useState<MemberLoadState>(() => ({
    key: requestKey,
    status: "loading",
    members: [],
  }));

  const [pendingRemoval, setPendingRemoval] = useState<{
    workspaceId: string;
    member: WorkspaceMember;
  } | null>(null);

  const [removing, setRemoving] = useState(false);

  const [removalError, setRemovalError] = useState<{
    workspaceId: string;
    message: string;
  } | null>(null);

  const isCurrentLoad = loadState.key === requestKey;

  const loading = !isCurrentLoad || loadState.status === "loading";
  const error = isCurrentLoad && loadState.status === "error";
  const members = isCurrentLoad ? loadState.members : [];

  const memberToRemove =
    pendingRemoval?.workspaceId === workspaceId ? pendingRemoval.member : null;

  const currentRemovalError =
    removalError?.workspaceId === workspaceId ? removalError.message : "";

  useEffect(() => {
    let active = true;

    workspaceService
      .getMembers(workspaceId)
      .then((result) => {
        if (!active) return;

        setLoadState({
          key: requestKey,
          status: "success",
          members: result,
        });
      })
      .catch(() => {
        if (!active) return;

        setLoadState({
          key: requestKey,
          status: "error",
          members: [],
        });
      });

    return () => {
      active = false;
    };
  }, [workspaceId, requestKey]);

  const refresh = useCallback(() => {
    setRemovalError(null);
    setRevision((previous) => previous + 1);
  }, []);

  const requestRemoval = useCallback(
    (member: WorkspaceMember) => {
      setRemovalError(null);
      setPendingRemoval({ workspaceId, member });
    },
    [workspaceId],
  );

  const cancelRemoval = useCallback(() => {
    if (!removing) {
      setPendingRemoval(null);
    }
  }, [removing]);

  const confirmRemoval = useCallback(async () => {
    if (!memberToRemove || removing) return;

    setRemoving(true);
    setRemovalError(null);

    try {
      await workspaceService.removeMember(workspaceId, memberToRemove.userId);

      setPendingRemoval(null);
      refresh();
    } catch {
      setPendingRemoval(null);

      setRemovalError({
        workspaceId,
        message:
          "Unable to remove this member. Check your permissions and try again.",
      });
    } finally {
      setRemoving(false);
    }
  }, [memberToRemove, removing, workspaceId, refresh]);

  return {
    loading,
    error,
    members,
    refresh,
    memberToRemove,
    currentRemovalError,
    removing,
    requestRemoval,
    cancelRemoval,
    confirmRemoval,
  };
}
