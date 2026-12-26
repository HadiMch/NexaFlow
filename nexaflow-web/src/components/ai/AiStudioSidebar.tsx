import {
  MessageSquare,
  PanelLeftClose,
  Plus,
  ShieldCheck,
} from "lucide-react";

interface AiStudioSidebarProps {
  conversationTitle: string;
  onNewChat: () => void;
  onCollapse: () => void;
}

export default function AiStudioSidebar({
  conversationTitle,
  onNewChat,
  onCollapse,
}: AiStudioSidebarProps) {
  return (
    <aside
      className="nf-ai-sidebar"
      id="nf-ai-conversation-sidebar"
      aria-label="AI conversations"
    >
      <div className="nf-ai-sidebar-heading">
        <h2>Conversations</h2>

        <button
          type="button"
          className="nf-ai-icon-button nf-focusable"
          onClick={onCollapse}
          aria-label="Collapse conversations"
          title="Collapse conversations"
        >
          <PanelLeftClose size={18} aria-hidden="true" />
        </button>
      </div>

      <button
        type="button"
        className="nf-ai-new-chat nf-focusable"
        onClick={onNewChat}
      >
        <Plus size={18} aria-hidden="true" />
        New chat
      </button>

      <div className="nf-ai-history">
        <p className="nf-ai-section-label">Current conversation</p>

        <div className="nf-ai-history-active">
          <MessageSquare size={16} aria-hidden="true" />
          <span title={conversationTitle}>{conversationTitle}</span>
        </div>
      </div>

      <div className="nf-ai-privacy-note">
        <ShieldCheck size={17} aria-hidden="true" />
        <span>
          This conversation is available only within your current account and workspace session.
        </span>
      </div>
    </aside>
  );
}
