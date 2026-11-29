import { act, renderHook } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import { useAiChat } from '../useAiChat'
import { aiAssistantService } from '../../../services/aiAssistantService'
import {
  resetSessionExpiration,
} from '../../../services/apiSecurity/sessionEvents'
import {
  clearWorkspace,
} from '../../../services/workspaceSelection'
import type { AiChatResponse } from '../../../types/aiAssistant'

vi.mock('../../../services/aiAssistantService', () => ({
  aiAssistantService: {
    sendMessage: vi.fn(),
  },
}))

const legacyKey = 'nexaflow-ai-chat-v1'

const response: AiChatResponse = {
  reply: 'Private assistant response',
  source: 'test',
  generatedAt: '2026-11-29T12:00:00Z',
}

describe('AI chat storage security', () => {
  beforeEach(() => {
    vi.resetAllMocks()
    localStorage.clear()
    sessionStorage.clear()
    clearWorkspace()
    resetSessionExpiration()
  })

  it('removes legacy conversations without loading them', () => {
    localStorage.setItem(
      legacyKey,
      JSON.stringify([
        {
          id: 'private',
          role: 'user',
          content: 'Private business information',
          timestamp: response.generatedAt,
        },
      ])
    )

    const { result } = renderHook(() => useAiChat())

    expect(localStorage.getItem(legacyKey)).toBeNull()
    expect(result.current.messages).toHaveLength(1)
    expect(result.current.messages[0].role).toBe('assistant')

    expect(JSON.stringify(result.current.messages))
      .not.toContain('Private business information')
  })

  it('does not persist new conversations in browser storage', async () => {
    vi.mocked(aiAssistantService.sendMessage)
      .mockResolvedValueOnce(response)

    const { result } = renderHook(() => useAiChat())

    await act(async () => {
      await result.current.sendMessage('Confidential question')
    })

    expect(result.current.messages).toHaveLength(3)
    expect(localStorage.length).toBe(0)
    expect(sessionStorage.length).toBe(0)
  })

  it('starts a fresh conversation after remounting', async () => {
    vi.mocked(aiAssistantService.sendMessage)
      .mockResolvedValueOnce(response)

    const first = renderHook(() => useAiChat())

    await act(async () => {
      await first.result.current.sendMessage('Private question')
    })

    first.unmount()

    const second = renderHook(() => useAiChat())

    expect(second.result.current.messages).toHaveLength(1)

    expect(JSON.stringify(second.result.current.messages))
      .not.toContain('Private question')
  })
})

