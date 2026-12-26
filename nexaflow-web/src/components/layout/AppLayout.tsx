import useDesktopNavigation from "../../hooks/useDesktopNavigation";

import { useEffect, useRef, useState } from 'react'
import { Outlet, useLocation } from 'react-router'

import Sidebar from './Sidebar'
import Topbar from './Topbar'

const SIDEBAR_STORAGE_KEY = 'nexaflow-sidebar-collapsed'

function loadSidebarPreference(): boolean {
  try {
    return localStorage.getItem(SIDEBAR_STORAGE_KEY) === 'true'
  } catch {
    return false
  }
}

export default function AppLayout() {
  const [collapsed, setCollapsed] =
    useState(loadSidebarPreference)

  const [mobileOpen, setMobileOpen] = useState(false)
  const location = useLocation()

  const desktop = useDesktopNavigation()
  const navigationOpen = mobileOpen && !desktop
  const previousFocus = useRef<HTMLElement | null>(null)

  const previousLocationKey = useRef(location.key)

  useEffect(() => {
    if (previousLocationKey.current === location.key) return

    previousLocationKey.current = location.key

    const frame = window.requestAnimationFrame(() => {
      setMobileOpen(false)
    })

    return () => window.cancelAnimationFrame(frame)
  }, [location.key])


  useEffect(() => {
    try {
      localStorage.setItem(
        SIDEBAR_STORAGE_KEY,
        String(collapsed)
      )
    } catch {
      // Sidebar still works without browser storage.
    }
  }, [collapsed])

  useEffect(() => {
    if (!navigationOpen) return

    const sidebar = document.getElementById('nexaflow-sidebar')

    if (!sidebar) return

    const closeButton = sidebar.querySelector<HTMLElement>(
      'button[aria-label="Close menu"]'
    )

    closeButton?.focus()

    function handleKeyboard(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        event.preventDefault()
        setMobileOpen(false)
        return
      }

      if (event.key !== 'Tab' || !sidebar) return

      const focusable = Array.from(
        sidebar.querySelectorAll<HTMLElement>(
          'a[href], button:not([disabled]), [tabindex="0"]'
        )
      ).filter((element) => element.getClientRects().length > 0)

      const first = focusable[0]
      const last = focusable[focusable.length - 1]

      if (!first || !last) {
        event.preventDefault()
        return
      }

      if (!sidebar.contains(document.activeElement)) {
        event.preventDefault()

        if (event.shiftKey) {
          last.focus()
        } else {
          first.focus()
        }

        return
      }

      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault()
        last.focus()
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault()
        first.focus()
      }
    }

    window.addEventListener('keydown', handleKeyboard)

    return () => {
      window.removeEventListener('keydown', handleKeyboard)

      const trigger = previousFocus.current

      if (trigger?.isConnected) {
        trigger.focus()
      }

      previousFocus.current = null
    }
  }, [navigationOpen])

  useEffect(() => {
    if (!navigationOpen) return

    const previousOverflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'

    return () => {
      document.body.style.overflow = previousOverflow
    }
  }, [navigationOpen])

  useEffect(() => {
    if (!desktop || !mobileOpen) return

    const frame = window.requestAnimationFrame(() => {
      setMobileOpen(false)
    })

    return () => window.cancelAnimationFrame(frame)
  }, [desktop, mobileOpen])

  return (
    <div
      className="flex min-h-screen"
      style={{ background: 'var(--nf-background)' }}
    >
      <Sidebar
        collapsed={collapsed}
        mobileOpen={navigationOpen}
        onToggleCollapse={() =>
          setCollapsed((previous) => !previous)
        }
        onCloseMobile={() => setMobileOpen(false)}
      />

      <div inert={navigationOpen} className="flex min-h-screen min-w-0 flex-1 flex-col">
        <Topbar
          onOpenMenu={() => {
            previousFocus.current =
              document.activeElement instanceof HTMLElement
                ? document.activeElement
                : null

            setMobileOpen(true)
          }}
        />

        <main
          key={location.pathname}
          className="nf-page min-w-0 flex-1 px-4 py-6 sm:px-6 lg:px-8 lg:py-8"
        >
          <div className="mx-auto w-full max-w-[1600px]">
            <Outlet />
          </div>
        </main>

        <footer
          className="border-t px-4 py-4 text-center text-xs sm:px-6 lg:px-8"
          style={{
            color: 'var(--nf-text-muted)',
            borderColor: 'var(--nf-border)',
          }}
        >
          NexaFlow · Business Management Platform
        </footer>
      </div>
    </div>
  )
}
