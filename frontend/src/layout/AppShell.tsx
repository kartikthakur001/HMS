import { useEffect, useRef, useState } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router'
import { useAuth } from '../auth/useAuth'
import { HOME_BY_ROLE } from '../auth/session'
import { NAV_BY_ROLE } from './nav'
import { Toasts } from '../notifications/Toasts'
import { useLiveNotifications } from '../notifications/useLiveNotifications'

function useMinutesLeft(expiresAt: number): number {
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 15_000)
    return () => window.clearInterval(timer)
  }, [])
  return Math.max(0, Math.ceil((expiresAt - now) / 60_000))
}

function ImpersonationBanner({ name, expiresAt, onEnd }: Readonly<{ name: string; expiresAt: number; onEnd: () => void }>) {
  const minutes = useMinutesLeft(expiresAt)
  return (
    <div className="banner" role="status">
      <span>
        <strong>Acting as {name}.</strong> Everything you do is logged under both names. Ends in {minutes} min.
      </span>
      <button type="button" className="btn btn-dark" onClick={onEnd}>
        End session
      </button>
    </div>
  )
}

// Below 800px wide (phones, small tablets) the side menu becomes a drawer behind a menu button,
// and a top bar keeps the user's name, role and Sign out in view. Desktop layout is unchanged.
// The breakpoint lives in index.css (@media (max-width: 799px)); keep the two in step.
export function AppShell() {
  const { session, logout, endImpersonation } = useAuth()
  const navigate = useNavigate()
  const { notifications, dismiss } = useLiveNotifications(session)
  const [menuOpen, setMenuOpen] = useState(false)
  const menuButton = useRef<HTMLButtonElement>(null)

  useEffect(() => {
    if (!menuOpen) return
    const onKey = (event: KeyboardEvent) => {
      if (event.key !== 'Escape') return
      setMenuOpen(false)
      menuButton.current?.focus()
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [menuOpen])

  if (!session) return null

  const closeMenu = () => setMenuOpen(false)
  const endSession = () => {
    endImpersonation()
    navigate('/admin/users', { replace: true })
  }

  return (
    <div className={menuOpen ? 'shell menu-open' : 'shell'}>
      <header className="topbar">
        <button
          ref={menuButton}
          type="button"
          className="menu-btn"
          aria-expanded={menuOpen}
          aria-controls="main-nav"
          aria-label={menuOpen ? 'Close menu' : 'Open menu'}
          onClick={() => setMenuOpen((open) => !open)}
        >
          <span className="menu-icon" aria-hidden="true" />
        </button>
        <span className="logo" aria-hidden="true">+</span>
        <div className="topbar-who">
          <span className="user-name">{session.userName}</span>
          <span className="role-chip">{session.role}</span>
        </div>
        <button type="button" className="btn btn-outline" onClick={logout}>
          Sign out
        </button>
      </header>
      {menuOpen && <div className="scrim" aria-hidden="true" onClick={closeMenu} />}
      <nav id="main-nav" className="sidebar" aria-label="Main">
        <div className="brand">
          <span className="logo" aria-hidden="true">+</span>
          <span>HMS</span>
          <span className="role-chip">{session.role}</span>
        </div>
        {NAV_BY_ROLE[session.role].map((item) => (
          <NavLink
            key={item.to}
            to={item.to}
            end={item.to === HOME_BY_ROLE[session.role]}
            className="nav-link"
            onClick={closeMenu}
          >
            {item.label}
          </NavLink>
        ))}
        <div className="sidebar-foot">
          <span className="user-name">{session.userName}</span>
          <button type="button" className="btn btn-outline" onClick={logout}>
            Sign out
          </button>
        </div>
      </nav>
      <main className="content">
        {session.impersonatorId && (
          <ImpersonationBanner name={session.userName} expiresAt={session.expiresAt} onEnd={endSession} />
        )}
        <Outlet />
      </main>
      <Toasts notifications={notifications} onDismiss={dismiss} />
    </div>
  )
}
