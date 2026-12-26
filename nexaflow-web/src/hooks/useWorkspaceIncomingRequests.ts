import { useEffect, useState } from "react";

import {
  getWorkspaceIncomingRequests,
  type WorkspaceIncomingRequest,
} from "../services/workspaceIncomingRequestsService";

export default function useWorkspaceIncomingRequests(
  sessionKey: string,
) {
  const [snapshot, setSnapshot] = useState<{
    key: string;
    requests: WorkspaceIncomingRequest[];
    error: boolean;
  } | null>(null);

  const [revision, setRevision] = useState(0);

  useEffect(() => {
    if (!sessionKey) return;

    let active = true;
    let controller: AbortController | null = null;

    async function load() {
      controller?.abort();

      const request = new AbortController();
      controller = request;

      try {
        const requests = await getWorkspaceIncomingRequests(
          request.signal,
        );

        if (active && !request.signal.aborted) {
          setSnapshot({
            key: sessionKey,
            requests,
            error: false,
          });
        }
      } catch {
        if (active && !request.signal.aborted) {
          setSnapshot({
            key: sessionKey,
            requests: [],
            error: true,
          });
        }
      }
    }

    function refreshVisible() {
      if (document.visibilityState === "visible") {
        void load();
      }
    }

    void load();

    const interval = window.setInterval(refreshVisible, 30000);

    window.addEventListener("focus", refreshVisible);
    document.addEventListener(
      "visibilitychange",
      refreshVisible,
    );

    return () => {
      active = false;
      controller?.abort();
      window.clearInterval(interval);
      window.removeEventListener("focus", refreshVisible);
      document.removeEventListener(
        "visibilitychange",
        refreshVisible,
      );
    };
  }, [sessionKey, revision]);

  const current =
    snapshot?.key === sessionKey ? snapshot : null;

  return {
    requests: current?.requests ?? [],
    error: current?.error ?? false,
    loading: Boolean(sessionKey && !current),
    refresh: () => setRevision((value) => value + 1),
  };
}