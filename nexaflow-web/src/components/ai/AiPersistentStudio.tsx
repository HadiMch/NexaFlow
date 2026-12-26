import AiBusinessInsightsPanel from "./AiBusinessInsightsPanel";
import AiWorkspaceDataMenu from "./AiWorkspaceDataMenu";
import { useAiStudioViewport } from "../../hooks/ai/useAiStudioViewport";
import {
  useCallback,
  useEffect,
  useRef,
  useState,
} from "react";

import {
  ChartNoAxesCombined,
  PanelLeftOpen,
  Plus,
  RotateCcw,
  Sparkles,
  Square,
} from "lucide-react";

import AiStudioWelcome from "./AiStudioWelcome";
import AiChatConversation from "./AiChatConversation";
import AiChatComposer from "./AiChatComposer";

import {
  AiPersistentConversationSidebar,
} from "./AiPersistentConversationSidebar";

import {
  useAiConversationHistory,
} from "../../hooks/ai/useAiConversationHistory";

import {
  useAiConversationSelection,
} from "../../hooks/ai/useAiConversationSelection";

import {
  useAiPersistentGeneration,
} from "../../hooks/ai/useAiPersistentGeneration";

import {
  mapPersistentMessages,
  mergePersistentMessages,
} from "../../utils/ai/persistentMessages";

import type {
  AiConversationTurn,
} from "../../types/aiConversations";

interface AiPersistentStudioProps {
  streamingEnabled?: boolean;
  businessContextAvailable?: boolean;
}

export default function AiPersistentStudio({
  streamingEnabled = false,
  businessContextAvailable = false,
}: AiPersistentStudioProps) {
  useAiStudioViewport();
  const [input, setInput] = useState("");
  const [insightsOpen, setInsightsOpen] = useState(false);
  const [includeBusinessContext, setIncludeBusinessContext] =
    useState(false);
  const [historyOpen, setHistoryOpen] = useState(() => window.matchMedia("(min-width: 768px)").matches);

  const starting = useRef(false);

  const mounted = useRef(false);

  useEffect(() => {
    mounted.current = true;

    return () => {
      mounted.current = false;
    };
  }, []);

  const history = useAiConversationHistory(true);
  const refreshHistory = history.refresh;

  const selection = useAiConversationSelection(
    refreshHistory,
  );

  const { setConversation } = selection;

  const handleCompleted = useCallback(
    (turn: AiConversationTurn) => {
      setConversation((previous) => {
        if (previous?.id !== turn.conversationId) {
          return previous;
        }

        return {
          ...previous,
          title: turn.title,
          updatedAt: turn.updatedAt,
          messages: mergePersistentMessages(
            previous.messages,
            [turn.userMessage, turn.assistantMessage],
          ),
        };
      });

      refreshHistory();
    },
    [setConversation, refreshHistory],
  );

  const generation = useAiPersistentGeneration(
    handleCompleted,
    streamingEnabled,
  );

  const busy = selection.busy || generation.sending;

  const messages = mapPersistentMessages(
    selection.conversation?.messages ?? [],
  );

  if (generation.pendingMessage) {
    messages.push({
      id: "pending-user-message",
      role: "user",
      content: generation.pendingMessage,
      timestamp: new Date().toISOString(),
    });
  }

  if (generation.sending && generation.streamedContent) {
    messages.push({
      id: "streaming-assistant-message",
      role: "assistant",
      content: generation.streamedContent,
      timestamp: new Date().toISOString(),
    });
  }

  async function handleSend(value: string) {
    setInsightsOpen(false);
    const normalized = value.trim();

    if (
      busy ||
      starting.current ||
      !normalized ||
      normalized.length > 1000
    ) {
      return;
    }

    starting.current = true;

    try {
      let id = selection.conversation?.id;

      if (!id) {
        const created = await selection.create();

        if (!created || !mounted.current) return;

        id = created.id;
      }

      if (!mounted.current) return;

      generation.send(
        id,
        normalized,
        businessContextAvailable && includeBusinessContext,
      );
      setIncludeBusinessContext(false);
      setInput("");
    } finally {
      starting.current = false;
    }
  }

  function closeMobileHistory() {
    if (window.matchMedia("(max-width: 767px)").matches) {
      setHistoryOpen(false);
    }
  }

  function handleNewChat() {
    if (busy || starting.current) return;

    generation.clear();
    setInsightsOpen(false);
    setIncludeBusinessContext(false);
    selection.clear();
    closeMobileHistory();
    setInput("");
  }

  function handleSelect(id: string) {
    if (busy || starting.current) return;

    generation.clear();
    setInsightsOpen(false);
    setIncludeBusinessContext(false);
    setInput("");
    closeMobileHistory();
    void selection.select(id);
  }

  return (
    <section
      className="nf-ai-studio"
      aria-label="NexaFlow AI Studio"
    >
      {historyOpen && (
        <AiPersistentConversationSidebar
          items={history.items}
          activeId={selection.conversation?.id ?? null}
          search={history.search}
          loading={history.loading}
          busy={busy}
          error={history.error}
          hasMore={history.hasMore}
          onSearch={history.setSearch}
          onSelect={handleSelect}
          onNewChat={handleNewChat}
          onRename={(id, title) => {
            void selection.rename(id, title);
          }}
          onDelete={(id) => {
            if (generation.retryRequest?.conversationId === id) {
              generation.clear();
    setInsightsOpen(false);
    setIncludeBusinessContext(false);
            }

            void selection.remove(id);
          }}
          onLoadMore={history.loadMore}
          onRefresh={history.refresh}
          onCollapse={() => setHistoryOpen(false)}
        />
      )}

      <div className="nf-ai-studio-main">
        <header className="nf-ai-studio-toolbar">
          <div className="nf-ai-toolbar-identity">
            {!historyOpen && (
              <>
                <button
                  type="button"
                  className="nf-ai-icon-button nf-focusable"
                  aria-label="Expand conversations"
                  aria-controls="nf-ai-conversation-sidebar"
                  onClick={() => setHistoryOpen(true)}
                >
                  <PanelLeftOpen size={19} />
                </button>

                <button
                  type="button"
                  className="nf-ai-icon-button nf-focusable"
                  aria-label="New chat"
                  disabled={busy}
                  onClick={handleNewChat}
                >
                  <Plus size={19} />
                </button>
              </>
            )}

            <div className="nf-ai-toolbar-brand">
              <Sparkles size={20} aria-hidden="true" />
            </div>

            <div className="min-w-0">
              <h2>NexaFlow AI</h2>
              <p>Intelligent workspace assistant</p>
            </div>
          </div>

          <div className="nf-ai-toolbar-actions">
            <button
              type="button"
              className="nf-ai-insights-button nf-focusable"
              aria-label="Open workspace intelligence"
              aria-pressed={insightsOpen}
              onClick={() => setInsightsOpen((previous) => !previous)}
            >
              <ChartNoAxesCombined size={17} aria-hidden="true" />
              <span>Insights</span>
            </button>

            <span className="nf-ai-provider">
              Powered by Groq
            </span>
          </div>
        </header>

        <div className="nf-ai-conversation">
          {insightsOpen ? (
            <AiBusinessInsightsPanel
              onClose={() => setInsightsOpen(false)}
            />
          ) : messages.length > 0 ? (
            <AiChatConversation
              key={selection.conversation?.id ?? "new-chat"}
              messages={messages}
              sending={generation.sending}
              onRegenerate={
                !busy &&
                !generation.retryRequest &&
                selection.conversation
                  ? () => {
                      if (!selection.conversation || starting.current) return;

                      generation.regenerate(
                        selection.conversation.id,
                        selection.conversation.messages,
                        businessContextAvailable && includeBusinessContext,
                      );

                      setIncludeBusinessContext(false);
                    }
                  : undefined
              }
            />
          ) : (
            <AiStudioWelcome
              onSelect={(value) => {
                void handleSend(value);
              }}
            />
          )}
        </div>

        <div hidden={insightsOpen} className={`nf-ai-composer-area ${
            messages.length === 0
              ? "nf-ai-composer-empty"
              : ""
          }`}
        >
          {generation.sending && (
            <div className="nf-ai-generation-controls">
              <button
                type="button"
                className="nf-ai-stop-button nf-focusable"
                onClick={generation.stop}
              >
                <Square size={14} />
                Stop generating
              </button>
            </div>
          )}

          {!busy && generation.retryRequest && (
            <div className="nf-ai-generation-controls">
              <button
                type="button"
                className="nf-ai-stop-button nf-focusable"
                title={
                  generation.retryRequest.request.includeBusinessContext
                    ? "Retry includes workspace data using the original request permissions."
                    : "Retry without current workspace statistics."
                }
                onClick={generation.retry}
              >
                <RotateCcw size={14} />
                {generation.retryRequest.request.includeBusinessContext
                  ? "Retry with workspace data"
                  : "Retry response"}
              </button>
            </div>
          )}





          <AiChatComposer
            tools={
              businessContextAvailable && (
                <AiWorkspaceDataMenu
                  key={selection.conversation?.id ?? "new-chat"}
                  enabled={includeBusinessContext}
                  disabled={busy}
                  onChange={setIncludeBusinessContext}
                />
              )
            }
            messages={messages}
            input={input}
            sending={busy}
            error={selection.error || generation.error}
            onInputChange={setInput}
            onSend={(value) => {
              void handleSend(value);
            }}
          />
        </div>
      </div>
    </section>
  );
}
