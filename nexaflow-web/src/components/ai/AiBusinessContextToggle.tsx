import { Database } from "lucide-react";

interface AiBusinessContextToggleProps {
  enabled: boolean;
  disabled?: boolean;
  onChange: (enabled: boolean) => void;
}

export default function AiBusinessContextToggle({
  enabled,
  disabled = false,
  onChange,
}: AiBusinessContextToggleProps) {
  return (
    <button
      type="button"
      className="nf-ai-business-context nf-focusable"
      aria-pressed={enabled}
      aria-label="Include current workspace data"
      disabled={disabled}
      onClick={() => onChange(!enabled)}
      title={
        enabled
          ? "Current workspace statistics will be shared with the AI provider."
          : "Include current workspace statistics in your AI request."
      }
    >
      <Database size={15} aria-hidden="true" />

      <span>Workspace data</span>

      <span className="nf-ai-context-status">
        {enabled ? "On" : "Off"}
      </span>
    </button>
  );
}
