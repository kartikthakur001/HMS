import { useEffect, useState } from 'react'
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

export function AppShell() {
  const { session, logout, endImpersonation } = useAuth()
  const navigate = useNavigate()
  const { notifications, dismiss } = useLiveNotifications(session)
  if (!session) return null

  const endSession = () => {
    endImpersonation()
    navigate('/admin/users', { replace: true })
  }

  return (
    <div className="shell">
      <nav className="sidebar" aria-label="Main">
        <div className="brand">
          <span className="logo" aria-hidden="true">+</span>
          <span>HMS</span>
          <span className="role-chip">{session.role}</span>
        </div>
        {NAV_BY_ROLE[session.role].map((item) => (
          <NavLink key={item.to} to={item.to} end={item.to === HOME_BY_ROLE[session.role]} className="nav-link">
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
