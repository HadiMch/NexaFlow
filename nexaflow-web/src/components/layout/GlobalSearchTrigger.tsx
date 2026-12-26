import { useAuth } from "../../context/AuthContext";
import useSessionGeneration from "../../hooks/useSessionGeneration";
import { getWorkspaceId } from "../../services/workspaceSelection";

import { useEffect, useState } from "react";
import { Search } from "lucide-react";

import GlobalSearchDialog from "./GlobalSearchDialog";

export default function GlobalSearchTrigger() {
  const { user } = useAuth();
  const generation = useSessionGeneration();

  const scope = `${user?.id ?? ""}:${user?.sessionId ?? ""}:${generation}:${getWorkspaceId() ?? ""}`;

  return <ScopedGlobalSearchTrigger key={scope} />;
}

function ScopedGlobalSearchTrigger() {
  const [open, setOpen] = useState(false);

  useEffect(() => {
    function handleShortcut(event: KeyboardEvent) {
      if (
        (event.ctrlKey || event.metaKey) &&
        event.key.toLowerCase() === "k"
      ) {
        if (!open && document.querySelector("dialog[open]")) {
          return;
        }

        event.preventDefault();
        setOpen((current) => !current);
      }
    }

    document.addEventListener("keydown", handleShortcut);

    return () => {
      document.removeEventListener("keydown", handleShortcut);
    };
  }, [open]);

  return (
    <>
      <button
        type="button"
        title="Search NexaFlow (Ctrl+K)"
        aria-label="Open global search"
        aria-keyshortcuts="Control+K Meta+K"
        aria-haspopup="dialog"
        aria-expanded={open}
        className="nf-topbar-icon nf-focusable"
        onClick={() => setOpen(true)}
      >
        <Search
          size={20}
          strokeWidth={1.8}
          aria-hidden="true"
        />
      </button>

      {open && (
        <GlobalSearchDialog
          onClose={() => setOpen(false)}
        />
      )}
    </>
  );
}
