import type { ChatMessage } from '../../types/aiAssistant'

export function createWelcomeMessage(): ChatMessage {
  return {
    id: crypto.randomUUID(),
    role: 'assistant',
    content:
      "Hello! I'm NexaFlow AI. I can help with business analysis, " +
      'programming, writing, problem-solving, and general questions. ' +
      'Choose a suggestion below or ask me anything!',
    timestamp: new Date().toISOString(),
  }
}

export function removeLegacyChatStorage(): void {
  try {
    localStorage.removeItem('nexaflow-ai-chat-v1')
  } catch {
    // Browser storage may be unavailable.
  }
}
