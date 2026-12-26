import { useState } from "react";
import {
  MessageSquare,
  PanelLeftClose,
  Pencil,
  Plus,
  Search,
  Trash2,
} from "lucide-react";

import type {
  AiConversationSummary,
} from "../../types/aiConversations";

interface Props {
  items: AiConversationSummary[];
  activeId: string | null;
  search: string;
  loading: boolean;
  busy: boolean;
  error: string;
  hasMore: boolean;
  onSearch: (value: string) => void;
  onSelect: (id: string) => void;
  onNewChat: () => void;
  onRename: (id: string, title: string) => void;
  onDelete: (id: string) => void;
  onLoadMore: () => void;
  onRefresh: () => void;
  onCollapse: () => void;
}

export function AiPersistentConversationSidebar({
  items,
  activeId,
  search,
  loading,
  busy,
  error,
  hasMore,
  onSearch,
  onSelect,
  onNewChat,
  onRename,
  onDelete,
  onLoadMore,
  onRefresh,
  onCollapse,
}: Props) {
  const [editingId, setEditingId] =
    useState<string | null>(null);

  const [title, setTitle] = useState("");

  const [deletingId, setDeletingId] =
    useState<string | null>(null);

  return (
    <aside
      className="nf-ai-sidebar"
      id="nf-ai-conversation-sidebar"
      aria-label="AI conversations"
    >
      <div className="nf-ai-history-heading">
        <strong>Conversations</strong>

        <button
          type="button"
          aria-label="Collapse conversation history"
          onClick={onCollapse}
        >
          <PanelLeftClose size={17} />
        </button>
      </div>

      <button
        type="button"
        className="nf-ai-new-chat"
        disabled={busy}
        onClick={onNewChat}
      >
        <Plus size={17} />
        New chat
      </button>

      <div className="nf-ai-history-search">
        <Search size={16} aria-hidden="true" />

        <input
          aria-label="Search conversations"
          placeholder="Search conversations"
          value={search}
          maxLength={160}
          onChange={(event) =>
            onSearch(event.target.value)
          }
        />
      </div>

      <div
        className="nf-ai-history-list"
        aria-busy={loading}
      >
        {loading && items.length === 0 && (
          <p role="status">Loading conversations...</p>
        )}

        {error && (
          <div role="alert" className="nf-ai-history-error">
            <p>{error}</p>
            <button type="button" onClick={onRefresh}>
              Try again
            </button>
          </div>
        )}

        {!loading && !error && items.length === 0 && (
          <p className="nf-ai-history-empty">
            {search
              ? "No matching conversations."
              : "Your conversations will appear here."}
          </p>
        )}

        {items.map((item) => (
          <div
            key={item.id}
            className={`nf-ai-history-entry ${
              item.id === activeId ? "is-active" : ""
            }`}
          >
            {editingId === item.id ? (
              <form
                className="nf-ai-history-edit"
                onSubmit={(event) => {
                  event.preventDefault();

                  if (!title.trim() || busy) return;

                  onRename(item.id, title.trim());
                  setEditingId(null);
                }}
              >
                <input
                  autoFocus
                  aria-label="Conversation title"
                  maxLength={160}
                  value={title}
                  onChange={(event) =>
                    setTitle(event.target.value)
                  }
                />

                <div>
                  <button
                    type="submit"
                    disabled={busy || !title.trim()}
                  >
                    Save
                  </button>

                  <button
                    type="button"
                    onClick={() => setEditingId(null)}
                  >
                    Cancel
                  </button>
                </div>
              </form>
            ) : deletingId === item.id ? (
              <div className="nf-ai-history-confirm">
                <p>Delete this conversation permanently?</p>

                <div>
                  <button
                    type="button"
                    disabled={busy}
                    className="nf-ai-delete-confirm"
                    onClick={() => {
                      onDelete(item.id);
                      setDeletingId(null);
                    }}
                  >
                    Delete
                  </button>

                  <button
                    type="button"
                    onClick={() => setDeletingId(null)}
                  >
                    Cancel
                  </button>
                </div>
              </div>
            ) : (
              <>
                <button
                  type="button"
                  className="nf-ai-history-select"
                  aria-current={
                    item.id === activeId ? "true" : undefined
                  }
                  disabled={busy}
                  onClick={() => onSelect(item.id)}
                  title={item.title}
                >
                  <MessageSquare size={15} />
                  <span>{item.title}</span>
                </button>

                <div className="nf-ai-history-actions">
                  <button
                    type="button"
                    aria-label={`Rename ${item.title}`}
                    disabled={busy}
                    onClick={() => {
                      setDeletingId(null);
                      setTitle(item.title);
                      setEditingId(item.id);
                    }}
                  >
                    <Pencil size={13} />
                  </button>

                  <button
                    type="button"
                    aria-label={`Delete ${item.title}`}
                    disabled={busy}
                    onClick={() => {
                      setEditingId(null);
                      setDeletingId(item.id);
                    }}
                  >
                    <Trash2 size={13} />
                  </button>
                </div>
              </>
            )}
          </div>
        ))}

        {hasMore && (
          <button
            type="button"
            className="nf-ai-history-more"
            disabled={loading || busy}
            onClick={onLoadMore}
          >
            {loading ? "Loading..." : "Load more"}
          </button>
        )}
      </div>

      <p className="nf-ai-history-privacy">
        Conversations are private to your account
        within this workspace.
      </p>
    </aside>
  );
}
