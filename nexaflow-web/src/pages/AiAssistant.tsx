import { useAiStudioViewport } from "../hooks/ai/useAiStudioViewport";
import AiPersistentStudio from "../components/ai/AiPersistentStudio";
import { useAiConversationCapabilities } from "../hooks/ai/useAiConversationCapabilities";

import { useState } from "react";
import {
  PanelLeftOpen,
  Sparkles,
  Square,
  Plus,
} from "lucide-react";

import AiStudioSidebar from "../components/ai/AiStudioSidebar";
import AiStudioWelcome from "../components/ai/AiStudioWelcome";
import AiChatConversation from "../components/ai/AiChatConversation";
import AiChatComposer from "../components/ai/AiChatComposer";

import { useAiChat } from "../hooks/ai/useAiChat";


import "../styles/ai-studio.css";

function AiTemporaryStudio() {
  useAiStudioViewport();
  const {
    messages,
    sending,
    error,
    sendMessage,
    clearChat,
    stopGeneration,
  } = useAiChat();

  const [input, setInput] = useState("");
  const [historyOpen, setHistoryOpen] = useState(() => window.matchMedia("(min-width: 768px)").matches);

  const firstQuestion = messages.find(
    (message) => message.role === "user",
  );

  const conversationTitle =
    firstQuestion?.content.slice(0, 80) ?? "New conversation";

  function handleSend(value: string) {
    if (sending || !value.trim()) return;

    void sendMessage(value);
    setInput("");
  }

  function handleNewChat() {
    clearChat();
    setInput("");
  }

  return (
    <section
      className="nf-ai-studio"
      aria-label="NexaFlow AI Studio"
    >
      {historyOpen && (
        <AiStudioSidebar
          conversationTitle={conversationTitle}
          onNewChat={handleNewChat}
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
                  onClick={() => setHistoryOpen(true)}
                  aria-label="Expand conversations"
                  aria-expanded={false}
                >
                  <PanelLeftOpen size={19} aria-hidden="true" />
                </button>

                <button
                  type="button"
                  className="nf-ai-icon-button nf-focusable"
                  onClick={handleNewChat}
                  aria-label="New chat"
                  title="New chat"
                >
                  <Plus size={19} aria-hidden="true" />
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

          <span className="nf-ai-provider">Powered by Groq</span>
        </header>

        <div className="nf-ai-conversation">
          {firstQuestion ? (
            <AiChatConversation
              messages={messages.filter((message, index) =>
                index !== 0 || message.role !== "assistant"
              )}
              sending={sending}
            />
          ) : (
            <AiStudioWelcome onSelect={handleSend} />
          )}
        </div>

        <div className={`nf-ai-composer-area ${firstQuestion ? "" : "nf-ai-composer-empty"}`}>
          {sending && (
            <div className="nf-ai-generation-controls">
              <button
                type="button"
                className="nf-ai-stop-button nf-focusable"
                onClick={stopGeneration}
              >
                <Square size={14} aria-hidden="true" />
                Stop generating
              </button>
            </div>
          )}

          <AiChatComposer
            messages={messages}
            input={input}
            sending={sending}
            error={error}
            onInputChange={setInput}
            onSend={handleSend}
          />
        </div>
      </div>
    </section>
  );
}


export default function AiAssistant() {
  const { availability, streaming, businessContext } = useAiConversationCapabilities();

  if (availability === "available") {
    return <AiPersistentStudio streamingEnabled={streaming} businessContextAvailable={businessContext} />;
  }

  if (availability === "disabled") {
    return <AiTemporaryStudio />;
  }

  return (
    <section
      className="nf-ai-studio"
      aria-label="NexaFlow AI Studio"
    >
      <div className="nf-ai-availability">
        {availability === "loading" ? (
          <p role="status">Preparing NexaFlow AI...</p>
        ) : (
          <>
            <h2>AI Studio is temporarily unavailable</h2>
            <p>Please refresh the page to try again.</p>
          </>
        )}
      </div>
    </section>
  );
}