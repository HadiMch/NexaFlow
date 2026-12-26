import { useCallback, useEffect, useRef, useState } from 'react'
import { aiAssistantService } from '../../services/aiAssistantService'
import { getAiChatErrorMessage } from '../../utils/ai/chatErrors'
import {
  createWelcomeMessage,
  removeLegacyChatStorage,
} from '../../utils/ai/chatStorage'
import {
  buildChatHistory,
  createUserMessage,
  createAssistantMessage,
} from '../../utils/ai/chatHistory'
import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
} from '../../services/apiSecurity/sessionEvents'
import {
  getWorkspaceRevision,
} from '../../services/workspaceSelection'
import type { ChatMessage } from '../../types/aiAssistant'

export function useAiChat() {
  const [messages, setMessages] = useState<ChatMessage[]>(
    () => [createWelcomeMessage()]
  )

  const [sending, setSending] = useState(false)
  const [error, setError] = useState('')

  const requestVersion = useRef(0)
  const sendingRef = useRef(false)
  const activeRequest = useRef<AbortController | null>(null)

  const cancelPendingRequest = useCallback(() => {
    ++requestVersion.current
    activeRequest.current?.abort()
    activeRequest.current = null
    sendingRef.current = false
  }, [])

  useEffect(() => {
    removeLegacyChatStorage()

    return cancelPendingRequest
  }, [cancelPendingRequest])

  const sendMessage = useCallback(
    async (value: string) => {
      const question = value.trim()

      if (!question || sendingRef.current) return

      sendingRef.current = true

      const version = ++requestVersion.current
      const sessionGeneration = captureSessionGeneration()
      const workspaceRevision = getWorkspaceRevision()
      const controller = new AbortController()

      activeRequest.current = controller

      const isCurrentRequest = () =>
        version === requestVersion.current &&
        !controller.signal.aborted &&
        isCurrentSessionGeneration(sessionGeneration) &&
        getWorkspaceRevision() === workspaceRevision

      const history = buildChatHistory(messages)

      setMessages((previous) => [
        ...previous,
        createUserMessage(question),
      ])

      setSending(true)
      setError('')

      try {
        const response = await aiAssistantService.sendMessage(
          question,
          history,
          controller.signal
        )

        if (!isCurrentRequest()) return

        setMessages((previous) => [
          ...previous,
          createAssistantMessage(
            response.reply,
            response.generatedAt
          ),
        ])
      } catch (err) {
        if (isCurrentRequest()) {
          setError(getAiChatErrorMessage(err))
        }
      } finally {
        if (version === requestVersion.current) {
          activeRequest.current = null
          sendingRef.current = false
          setSending(false)
        }
      }
    },
    [messages]
  )

  const stopGeneration = useCallback(() => {
    cancelPendingRequest()
    setSending(false)
    setError('')
  }, [cancelPendingRequest])

  const clearChat = useCallback(() => {
    cancelPendingRequest()

    setMessages([createWelcomeMessage()])
    setSending(false)
    setError('')
  }, [cancelPendingRequest])

  return {
    messages,
    sending,
    error,
    sendMessage,
    clearChat,
    stopGeneration,
  }
}
