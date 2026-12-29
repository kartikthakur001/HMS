import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import * as api from '../api/client'
import { signUpPatient } from '../api/signup'
import { AuthContext, type AuthValue } from './context'
import { isExpired, sessionFromToken, type Session } from './session'

// Tokens live in sessionStorage: they survive a reload but not a closed tab.
// Trade-off: any script on the page can read them (same as localStorage). Moving to an
// httpOnly cookie would need a backend change, so it is left for later.
const TOKEN_KEY = 'hms.token'
const ADMIN_TOKEN_KEY = 'hms.adminToken' // the admin's own token, kept while impersonating

function restore(key: string): Session | null {
  const token = sessionStorage.getItem(key)
  if (!token) return null
  try {
    const session = sessionFromToken(token)
    if (!isExpired(session)) return session
  } catch {
    // fall through: a malformed token is treated as signed out
  }
  sessionStorage.removeItem(key)
  return null
}

export function AuthProvider({ children }: Readonly<{ children: ReactNode }>) {
  const [session, setSession] = useState<Session | null>(() => restore(TOKEN_KEY))

  const adopt = useCallback((token: string) => {
    const next = sessionFromToken(token)
    sessionStorage.setItem(TOKEN_KEY, token)
    setSession(next)
    return next
  }, [])

  const logout = useCallback(() => {
    sessionStorage.removeItem(TOKEN_KEY)
    sessionStorage.removeItem(ADMIN_TOKEN_KEY)
    setSession(null)
  }, [])

  const endImpersonation = useCallback(() => {
    const admin = restore(ADMIN_TOKEN_KEY)
    sessionStorage.removeItem(ADMIN_TOKEN_KEY)
    if (admin) {
      sessionStorage.setItem(TOKEN_KEY, admin.token)
      setSession(admin)
    } else {
      logout()
    }
  }, [logout])

  // The API refused the token in use. A late answer about an earlier token (say, one replaced by a password change) is ignored.
  useEffect(() => {
    api.setTokenRefusedHandler((token) => {
      if (token !== sessionStorage.getItem(TOKEN_KEY)) return
      if (session?.impersonatorId) endImpersonation()
      else logout()
    })
    return () => api.setTokenRefusedHandler(() => {})
  }, [session, endImpersonation, logout])

  // Sign out (or drop back to the admin) when the current token expires, e.g. the 15-minute impersonation limit.
  useEffect(() => {
    if (!session) return
    const timer = window.setTimeout(
      () => (session.impersonatorId ? endImpersonation() : logout()),
      Math.max(0, session.expiresAt - Date.now()),
    )
    return () => window.clearTimeout(timer)
  }, [session, endImpersonation, logout])

  const value = useMemo<AuthValue>(
    () => ({
      session,
      login: async (email, password) => adopt(await api.login(email, password)),
      // A new patient is signed in with the token the sign-up returns.
      signUp: async (request) => adopt(await signUpPatient(request)),
      changePassword: async (currentPassword, newPassword) => {
        if (!session) throw new Error('Sign in first')
        adopt(await api.changePassword(currentPassword, newPassword, session.token))
      },
      logout,
      startImpersonation: async (userId) => {
        if (session?.role !== 'Admin') throw new Error('Only an admin can impersonate')
        const token = await api.impersonate(userId, session.token)
        sessionStorage.setItem(ADMIN_TOKEN_KEY, session.token)
        return adopt(token)
      },
      endImpersonation,
    }),
    [session, adopt, logout, endImpersonation],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
