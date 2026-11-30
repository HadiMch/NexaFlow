import { act, renderHook } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import { useAiChat } from '../useAiChat'
import { aiAssistantService } from '../../../services/aiAssistantService'
import {
  resetSessionExpiration,
} from '../../../services/apiSecurity/sessionEvents'
import {
  clearWorkspace,
  initializeWorkspace,
} from '../../../services/workspaceSelection'
import type { AiChatResponse } from '../../../types/aiAssistant'

vi.mock('../../../services/aiAssistantService', () => ({
  aiAssistantService: {
    sendMessage: vi.fn(),
  },
}))

const response: AiChatResponse = {
  reply: 'Private assistant response',
  source: 'test',
  generatedAt: '2026-11-29T12:00:00Z',
}

function createPendingResponse() {
  let resolve!: (value: AiChatResponse) => void

  const promise = new Promise<AiChatResponse>((complete) => {
    resolve = complete
  })

  vi.mocked(aiAssistantService.sendMessage)
    .mockReturnValueOnce(promise)

  return { resolve }
}

describe('AI chat session isolation', () => {
  beforeEach(() => {
    vi.resetAllMocks()
    localStorage.clear()
    sessionStorage.clear()
    clearWorkspace()
    resetSessionExpiration()
  })

  it('rejects responses from an outdated authentication generation', async () => {
    const pending = createPendingResponse()
    const { result } = renderHook(() => useAiChat())

    let request!: Promise<void>

    act(() => {
      request = result.current.sendMessage('Question')
    })

    resetSessionExpiration()

    await act(async () => {
      pending.resolve(response)
      await request
    })

    expect(JSON.stringify(result.current.messages))
      .not.toContain(response.reply)
  })

  it('rejects responses after a workspace change', async () => {
    const pending = createPendingResponse()

    initializeWorkspace({
      sessionId: "1234567890abcdef1234567890abcdef", id: 'account-a',
      email: 'account-a@example.com',
      workspaces: [
        { id: 'workspace-a', name: 'Workspace A', role: 'Owner' },
      ],
    })

    const { result } = renderHook(() => useAiChat())

    let request!: Promise<void>

    act(() => {
      request = result.current.sendMessage('Question')
    })

    initializeWorkspace({
      sessionId: "abcdef1234567890abcdef1234567890", id: 'account-b',
      email: 'account-b@example.com',
      workspaces: [
        { id: 'workspace-b', name: 'Workspace B', role: 'Owner' },
      ],
    })

    await act(async () => {
      pending.resolve(response)
      await request
    })

    expect(JSON.stringify(result.current.messages))
      .not.toContain(response.reply)
  })
})
