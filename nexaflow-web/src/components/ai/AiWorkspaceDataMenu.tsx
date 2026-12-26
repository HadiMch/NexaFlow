import { useId, useState } from "react";
import { ChevronDown, Database } from "lucide-react";
import AiBusinessContextToggle from "./AiBusinessContextToggle";

interface AiWorkspaceDataMenuProps {
  enabled: boolean;
  disabled?: boolean;
  onChange: (enabled: boolean) => void;
}

export default function AiWorkspaceDataMenu({
  enabled,
  disabled = false,
  onChange,
}: AiWorkspaceDataMenuProps) {
  const [open, setOpen] = useState(false);
  const panelId = useId();

  return (
    <div
      className="nf-ai-compact-menu"
      onKeyDown={(event) => {
        if (event.key === "Escape" && open) {
          event.stopPropagation();
          setOpen(false);

          event.currentTarget
            .querySelector<HTMLButtonElement>("button")
            ?.focus();
        }
      }}
    >
      <button
        type="button"
        className="nf-ai-compact-tool nf-focusable"
        aria-expanded={open}
        aria-controls={panelId}
        onClick={() => setOpen((previous) => !previous)}
      >
        <Database size={14} aria-hidden="true" />
        <span>Workspace data</span>

        <span className="nf-ai-context-status">
          {enabled ? "On" : "Off"}
        </span>

        <ChevronDown size={13} aria-hidden="true" />
      </button>

      {open && (
        <section
          id={panelId}
          className="nf-ai-tool-popover"
          aria-label="Workspace data settings"
        >
          <h3>Workspace data</h3>

          <p>
            Include current workspace statistics in your next AI request.
            These statistics, your message and eligible conversation
            history may be processed by Groq.
          </p>

          <AiBusinessContextToggle
            enabled={enabled}
            disabled={disabled}
            onChange={(value) => {
              onChange(value);
              setOpen(false);
            }}
          />

          <p>
            When disabled, current workspace statistics are excluded.
            Your message and eligible history are still processed
            by Groq.
          </p>
        </section>
      )}
    </div>
  );
}
