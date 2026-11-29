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

describe('AI chat request cancellation', () => {
  beforeEach(() => {
    vi.resetAllMocks()
    localStorage.clear()
    sessionStorage.clear()
    clearWorkspace()
    resetSessionExpiration()
  })

  it('cancels pending requests on unmount', async () => {
    const pending = createPendingResponse()
    const { result, unmount } = renderHook(() => useAiChat())

    let request!: Promise<void>

    act(() => {
      request = result.current.sendMessage('Question')
    })

    const signal = vi.mocked(aiAssistantService.sendMessage)
      .mock.calls[0][2]

    expect(signal?.aborted).toBe(false)

    unmount()

    expect(signal?.aborted).toBe(true)

    pending.resolve(response)
    await request
  })

  it('cancels pending requests when starting a new chat', async () => {
    const pending = createPendingResponse()
    const { result } = renderHook(() => useAiChat())

    let request!: Promise<void>

    act(() => {
      request = result.current.sendMessage('Private question')
    })

    const signal = vi.mocked(aiAssistantService.sendMessage)
      .mock.calls[0][2]

    act(() => {
      result.current.clearChat()
    })

    expect(signal?.aborted).toBe(true)

    await act(async () => {
      pending.resolve(response)
      await request
    })

    expect(result.current.messages).toHaveLength(1)
    expect(result.current.sending).toBe(false)
    expect(result.current.error).toBe('')
  })
})

