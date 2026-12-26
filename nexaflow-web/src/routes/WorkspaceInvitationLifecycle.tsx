import { useLayoutEffect, useRef } from "react";
import { useLocation } from "react-router";

import { useAuth } from "../context/AuthContext";

import {
  captureWorkspaceInvitation,
  clearWorkspaceInvitation,
  WORKSPACE_INVITATION_PATH,
} from "../services/workspaceInvitationVerificationSession";

import {
  isWorkspaceInvitationNavigation,
} from "../utils/workspaceInvitationNavigation";

import useSessionGeneration from "../hooks/useSessionGeneration";

export default function WorkspaceInvitationLifecycle() {
  const { pathname, state, hash, search } = useLocation();

  const { status, user } = useAuth();
  const generation = useSessionGeneration();

  const previousAccount = useRef<{
    userId: string;
    generation: number;
  } | null>(null);

  const userId = user?.id ?? null;

  useLayoutEffect(() => {
    if (pathname === WORKSPACE_INVITATION_PATH) {
      captureWorkspaceInvitation();
    } else if (!isWorkspaceInvitationNavigation(pathname, state)) {
      clearWorkspaceInvitation();
    }
  }, [pathname, state, hash, search]);

  useLayoutEffect(() => {
    const previous = previousAccount.current;

    if (previous) {
      if (
        status === "anonymous" ||
        generation !== previous.generation ||
        (status === "authenticated" && userId !== previous.userId)
      ) {
        clearWorkspaceInvitation();
      }
    }

    if (status === "authenticated" && userId) {
      previousAccount.current = {
        userId,
        generation,
      };
    } else if (status === "anonymous") {
      previousAccount.current = null;
    }
  }, [status, userId, generation]);

  useLayoutEffect(() => {
    function handlePageHide() {
      clearWorkspaceInvitation();
    }

    window.addEventListener("pagehide", handlePageHide);

    return () => {
      window.removeEventListener("pagehide", handlePageHide);
    };
  }, []);

  return null;
}
